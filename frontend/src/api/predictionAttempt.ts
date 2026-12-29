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

export function createUuid(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID()
  }
  const bytes = new Uint8Array(16)
  if (typeof crypto !== 'undefined' && typeof crypto.getRandomValues === 'function') {
    crypto.getRandomValues(bytes)
  } else {
    for (let i = 0; i < bytes.length; i += 1) bytes[i] = Math.floor(Math.random() * 256)
  }
  bytes[6] = (bytes[6] & 0x0f) | 0x40
  bytes[8] = (bytes[8] & 0x3f) | 0x80
  const hex = Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('')
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`
}

// Keep an unacknowledged POST in this tab, scoped to the same event and account.
export async function attemptSlot(eventId: string, isDemo: boolean) {
  let owner = 'demo'
  if (!isDemo) {
    const token = sessionStorage.getItem('sporim.accessToken') ?? ''
    if (typeof crypto !== 'undefined' && crypto.subtle) {
      const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(token))
      owner = Array.from(new Uint8Array(digest), byte => byte.toString(16).padStart(2, '0')).join('')
    } else {
      let hash = 2166136261
      for (let i = 0; i < token.length; i += 1) {
        hash ^= token.charCodeAt(i)
        hash = Math.imul(hash, 16777619)
      }
      owner = `fallback-${(hash >>> 0).toString(16).padStart(8, '0')}`
    }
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
