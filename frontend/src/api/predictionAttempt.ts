export interface PredictionBody {
  outcomeId: string
  stake: number
  thesis?: string
  estimatedProbability?: number
  expectedCoefficient?: number
}

export interface PredictionAttempt {
  key: string
  body: PredictionBody
}

export class PredictionRejected extends Error {
  closed: boolean

  constructor(message: string, closed = false, readonly coefficientChanged = false) {
    super(message)
    this.closed = closed
  }
}

// Keep an unacknowledged POST in this tab, scoped to the same event and account.
export async function attemptSlot(eventId: string, isDemo: boolean) {
  let owner = 'demo'
  if (!isDemo) {
    const token = sessionStorage.getItem('sporim.accessToken') ?? ''
    const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(token))
    owner = Array.from(new Uint8Array(digest), byte => byte.toString(16).padStart(2, '0')).join('')
  }
  return `sporim.pending-prediction.${owner}.${eventId}`
}

export function readAttempt(slot: string): PredictionAttempt | null {
  const raw = sessionStorage.getItem(slot)
  if (raw === null) return null
  const attempt = JSON.parse(raw)
  if (!attempt || typeof attempt.key !== 'string' || typeof attempt.body?.outcomeId !== 'string'
      || !Number.isSafeInteger(attempt.body.stake) || attempt.body.stake < 0
      || (attempt.body.expectedCoefficient !== undefined
        && (!Number.isFinite(attempt.body.expectedCoefficient) || attempt.body.expectedCoefficient < 1))
      || (attempt.body.estimatedProbability !== undefined
        && (!Number.isSafeInteger(attempt.body.estimatedProbability)
          || attempt.body.estimatedProbability < 1 || attempt.body.estimatedProbability > 99))
      || (attempt.body.thesis !== undefined && typeof attempt.body.thesis !== 'string')) {
    throw new Error('Не удалось восстановить отправленный прогноз')
  }
  return attempt
}
