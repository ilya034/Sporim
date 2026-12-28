import { attemptSlot, readAttempt, PredictionRejected, type PredictionBody } from './predictionAttempt'
import { mockWallet } from '../data/mockWallet'
import type { CancellationQuote, EventDetails, Outcome, UserPredictionSummary } from '../types'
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
    ...prediction, cancellationQuote: demoCancellationQuote(prediction.stakeAmount, prediction.coefficient),
  }))
  return [...predictions, ...(event.myPrediction ? [event.myPrediction] : [])]
}

export function sessionHeaders() {
  const token = typeof sessionStorage !== 'undefined' ? sessionStorage.getItem('sporim.accessToken') : null
  return token ? { Authorization: `Bearer ${token}` } : undefined
}

export function acceptsPredictions(event: EventDetails) {
  return event.status === 'open' && Date.parse(event.acceptUntil) > Date.now()
}

export function demoCoefficient(outcome: Outcome, outcomeCount: number) {
  const percent = outcome.consensusPercent ?? 100 / outcomeCount
  return Math.round(10000 / Math.max(5, percent)) / 100
}

interface PredictionResponse {
  prediction: UserPredictionSummary
  updatedBalance: number
  isDuplicateReplay: boolean
}

export async function submitPrediction(
  event: EventDetails,
  request: PredictionBody,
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

    const coefficient = demoCoefficient(outcome, event.outcomes.length)
    const createdAt = new Date().toISOString()
    const shortCode = `demo-${key.replace(/-/g, '').slice(0, 8)}`
    const prediction: UserPredictionSummary = {
      id: key,
      coefficient,
      cancellationQuote: demoCancellationQuote(request.stake, coefficient),
      thesisText: request.thesis ?? null,
      estimatedProbability: request.estimatedProbability ?? null,
      shortCode,
      proofUrl: `/p/${shortCode}`,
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
    if (response.status === 409 && error?.code === 'COEFFICIENT_CHANGED') {
      throw new PredictionRejected('Коэффициент изменился. Проверьте его и подтвердите ставку заново.', false, true)
    }
    if (response.status === 409 && error?.code === 'INSUFFICIENT_BALANCE') {
      throw new PredictionRejected(error?.message ?? 'Недостаточно баллов для этой ставки')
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

function demoCancellationQuote(stake: number, coefficient = 1.8): CancellationQuote | null {
  if (stake <= 0) return null
  const deductionPercent = coefficient <= 1.5 ? 20 : coefficient < 2 ? 30 : 50
  const refundAmount = Number(BigInt(stake) * BigInt(100 - deductionPercent) / 100n)
  return { coefficient, deductionPercent, refundAmount }
}

export async function cancelPrediction(event: EventDetails, predictionId: string, isDemo: boolean): Promise<{
  prediction: UserPredictionSummary
  updatedBalance: number
}> {
  if (isDemo) {
    const state = readDemoState()
    const prediction = demoPredictions(state, event.id).find(item => item.id === predictionId)
    if (!prediction) throw new Error('Ставка не найдена')
    const quote = demoCancellationQuote(prediction.stakeAmount, prediction.coefficient)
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
  if (!response.ok) {
    if (response.status === 401) throw new Error('Сессия истекла. Войдите повторно')
    if (response.status === 409 && result?.code === 'PREDICTION_NOT_CANCELABLE') {
      throw new Error(result?.message ?? 'Срок отмены ставки истёк')
    }
    throw new Error(result?.message ?? 'Не удалось отменить ставку')
  }
  if (result?.prediction?.id !== predictionId || !result.prediction.canceledAt
      || !Number.isSafeInteger(result.updatedBalance) || result.updatedBalance < 0) {
    throw new Error('Ответ об отмене неполный. Повторите запрос')
  }
  return result
}
