import { useRef, useState } from 'react'
import { cancelPrediction } from '../api/predictions'
import type { EventDetails, UserPredictionSummary } from '../types'

interface CancelStakeProps {
  event: EventDetails
  prediction: UserPredictionSummary
  isDemo: boolean
  canCancel: boolean
  onCanceled: (prediction: UserPredictionSummary, balance: number) => void
}

export function CancelStake({ event, prediction, isDemo, canCancel, onCanceled }: CancelStakeProps) {
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const submitting = useRef(false)
  const quote = prediction.cancellationQuote
  if (!quote || (!canCancel && !confirming)) return null

  async function confirm() {
    if (submitting.current) return
    submitting.current = true
    setBusy(true)
    setError('')
    try {
      const result = await cancelPrediction(event, prediction.id, isDemo)
      onCanceled(result.prediction, result.updatedBalance)
    } catch (cause) {
      setError(cause instanceof TypeError || (cause instanceof DOMException && cause.name === 'TimeoutError')
        ? 'Связь с сервером прервалась. Можно повторить запрос.'
        : cause instanceof Error ? cause.message : 'Не удалось отменить ставку')
    } finally {
      submitting.current = false
      setBusy(false)
    }
  }

  return (
    <div className="panel-note">
      {confirming ? (
        <>
          <span>Подтверждение отмены</span>
          <small>Коэффициент {quote.coefficient.toLocaleString('ru-RU')} · удержание {quote.deductionPercent}%</small>
          <small>Вернётся {quote.refundAmount} б. из {prediction.stakeAmount} б.</small>
          {!canCancel && !error && !busy && <small>Срок отмены истёк.</small>}
          {error && <small className="prediction-error" role="alert">{error}</small>}
          <div className="prediction-controls">
            <button type="button" className="button button-secondary" disabled={busy}
              onClick={() => { setConfirming(false); setError('') }}>Оставить ставку</button>
            <button type="button" className="button button-primary" disabled={busy || (!canCancel && !error)}
              onClick={confirm}>{busy ? 'Отменяем…' : 'Подтвердить отмену'}</button>
          </div>
        </>
      ) : (
        <button type="button" className="button button-secondary" onClick={() => setConfirming(true)}>
          Отменить ставку
        </button>
      )}
    </div>
  )
}
