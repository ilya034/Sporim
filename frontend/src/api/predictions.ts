import { attemptSlot, readAttempt, PredictionRejected } from './predictionAttempt'
import { mockWallet } from '../data/mockWallet'
import type { CancellationQuote, EventDetails, UserPredictionSummary } from '../types'
import type { WalletSummary } from './wallet'

const demoStorageKey = 'sporim.demo-predictions'
const baseUrl = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')

interface DemoState {
  wallet: WalletSummary
  predictions: Record<string, UserPredictionSummary | UserPredictionSummary[]>
}

function readDemoState(): DemoState {
  const saved = sessionStorage.getItem(demoStorageKey)
  return saved ? JSON.parse(saved) as DemoState : { wallet: structuredClone(mockWallet), predictions: {} }
}

export function getDemoWallet() {
  return readDemoState().wallet
}

function demoPredictions(state: DemoState, eventId: string): UserPredictionSummary[] {
  const saved = state.predictions[eventId]
  return Array.isArray(saved) ? saved : saved ? [saved] : []
}

export function getDemoPredictions(event: EventDetails) {
  const predictions = demoPredictions(readDemoState(), event.id).map(prediction => ({
    ...prediction, cancellationQuote: demoCancellationQuote(prediction.stakeAmount),
  }))
  return [...predictions, ...(event.myPrediction ? [event.myPrediction] : [])]
}

export function sessionHeaders() {
  const token = sessionStorage.getItem('sporim.accessToken')
  return token ? { Authorization: `Bearer ${token}` } : undefined
}

export function acceptsPredictions(event: EventDetails) {
  return event.status === 'open' && Date.parse(event.acceptUntil) > Date.now()
}

interface PredictionRequest {
  thesis?: string
  outcomeId: string
  stake: number
}

interface PredictionResponse {
  prediction: UserPredictionSummary
  updatedBalance: number
  isDuplicateReplay: boolean
}

export async function submitPrediction(
  event: EventDetails,
  request: PredictionRequest,
  key: string,
  isDemo: boolean,
): Promise<PredictionResponse> {
  // Use the immutable confirmed body for both the first POST and a recovered retry.
  const owner = sessionHeaders()?.Authorization
  const slot = await attemptSlot(event.id, isDemo)
  if (!isDemo && owner !== sessionHeaders()?.Authorization) throw new Error('Сессия изменилась')
  const confirmed = readAttempt(slot)
  if (confirmed) {
    if (confirmed.key !== key) throw new Error('Уже есть прогноз, ожидающий подтверждения сервера')
    request = confirmed.body
  }
  if (isDemo) {
    const state = readDemoState()
    const predictions = demoPredictions(state, event.id)
    const existing = predictions.find(prediction => prediction.id === key)
    if (existing) {
      return { prediction: existing, updatedBalance: state.wallet.balance, isDuplicateReplay: true }
    }

    if (!acceptsPredictions(event)) throw new Error('Приём прогнозов уже закрыт')
    const outcome = event.outcomes.find((item) => item.id === request.outcomeId)
    if (!outcome || !Number.isSafeInteger(request.stake) || request.stake < 0) {
      throw new Error('Проверь выбранный исход и ставку')
    }
    if (request.stake > state.wallet.balance) throw new Error('Недостаточно баллов')

    const createdAt = new Date().toISOString()
    const prediction: UserPredictionSummary = {
      id: key,
      cancellationQuote: demoCancellationQuote(request.stake),
      thesisText: request.thesis ?? null,
      shortCode: '',
      proofUrl: '',
      outcomeId: outcome.id,
      outcomeTitle: outcome.title,
      stakeAmount: request.stake,
      createdAt,
      isWin: null,
    }
    state.predictions[event.id] = [prediction, ...predictions]
    state.wallet.balance -= request.stake
    state.wallet.updatedAt = createdAt
    if (request.stake > 0) {
      state.wallet.transactions.unshift({
        id: key,
        amountDelta: -request.stake,
        reason: 'prediction_stake',
        referenceType: 'prediction',
        referenceId: key,
        description: event.title,
        createdAt,
      })
    }
    sessionStorage.setItem(demoStorageKey, JSON.stringify(state))
    return { prediction, updatedBalance: state.wallet.balance, isDuplicateReplay: false }
  }

  const headers = sessionHeaders()
  if (!headers) throw new Error('Войдите, чтобы сделать прогноз')
  const response = await fetch(`${baseUrl}/api/v1/events/${encodeURIComponent(event.id)}/predictions`, {
    signal: AbortSignal.timeout(15000),
    method: 'POST',
    headers: { ...headers, 'Content-Type': 'application/json', 'Idempotency-Key': key },
    body: JSON.stringify(request),
  })
  if (!response.ok) {
    const error = await response.json().catch(() => null)
    if (response.status === 409 && error?.code === 'EVENT_CLOSED') {
      throw new PredictionRejected('Приём прогнозов уже закрыт', true)
    }
    if ([400, 403, 404, 422].includes(response.status)) {
      throw new PredictionRejected(error?.message ?? 'Сервер отклонил прогноз')
    }
    if (response.status === 401) throw new Error('Сессия истекла. Войдите повторно')
    if (error?.code === 'EVENT_CLOSED') throw new Error('Приём прогнозов уже закрыт')
    throw new Error(error?.message ?? 'Не удалось отправить прогноз. Попробуй ещё раз')
  }
  return response.json() as Promise<PredictionResponse>
}

function demoCancellationQuote(stake: number): CancellationQuote | null {
  if (stake <= 0) return null
  // The demo uses the same fixed coefficient as the mock API.
  return { coefficient: 1.8, deductionPercent: 30, refundAmount: Number(BigInt(stake) * 70n / 100n) }
}

export async function cancelPrediction(event: EventDetails, predictionId: string, isDemo: boolean): Promise<{
  prediction: UserPredictionSummary
  updatedBalance: number
}> {
  if (isDemo) {
    const state = readDemoState()
    const prediction = demoPredictions(state, event.id).find(item => item.id === predictionId)
    if (!prediction) throw new Error('Ставка не найдена')
    const quote = demoCancellationQuote(prediction.stakeAmount)
    if (!quote) throw new Error('У прогноза нет ставки')
    if (!prediction.canceledAt) {
      if (!acceptsPredictions(event) || prediction.isWin != null) {
        throw new Error('Срок отмены ставки истёк')
      }
      const now = new Date().toISOString()
      prediction.canceledAt = now
      if (quote.refundAmount > 0) {
        state.wallet.balance += quote.refundAmount
        state.wallet.updatedAt = now
        state.wallet.transactions.unshift({
          id: crypto.randomUUID(),
          amountDelta: quote.refundAmount,
          reason: 'refund',
          referenceType: 'prediction',
          referenceId: prediction.id,
          description: `Частичный возврат за отмену ставки: ${event.title}`,
          createdAt: now,
        })
      }
      sessionStorage.setItem(demoStorageKey, JSON.stringify(state))
    }
    return { prediction: { ...prediction, cancellationQuote: quote }, updatedBalance: state.wallet.balance }
  }

  const headers = sessionHeaders()
  if (!headers) throw new Error('Войдите, чтобы отменить ставку')
  const response = await fetch(`${baseUrl}/api/v1/predictions/${encodeURIComponent(predictionId)}/cancel`, {
    method: 'POST',
    headers,
    signal: AbortSignal.timeout(15000),
  })
  const result = await response.json().catch(() => null)
  if (!response.ok) throw new Error(result?.message ?? 'Не удалось отменить ставку')
  if (result?.prediction?.id !== predictionId || !result.prediction.canceledAt
      || !Number.isSafeInteger(result.updatedBalance) || result.updatedBalance < 0) {
    throw new Error('Ответ об отмене неполный. Повторите запрос')
  }
  return result
}
