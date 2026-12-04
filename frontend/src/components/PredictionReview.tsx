import type { PredictionAttempt } from '../api/predictionAttempt'

interface ReviewProps {
  attempt: PredictionAttempt
  outcome: string
  pending: boolean
  busy: boolean
  onEdit: () => void
  onConfirm: () => void
}

export function PredictionReview({ attempt, outcome, pending, busy, onEdit, onConfirm }: ReviewProps) {
  return (
    <section className="panel-note prediction-review" aria-label="Подтверждение прогноза">
      <h3>{pending ? 'Проверка отправленного прогноза' : 'Проверь свой прогноз'}</h3>
      <dl>
        <dt>Исход</dt><dd>{outcome}</dd>
        <dt>Ставка</dt><dd>{attempt.body.stake} б.</dd>
        {attempt.body.thesis && <><dt>Пояснение</dt><dd>{attempt.body.thesis}</dd></>}
      </dl>
      <small>{pending
        ? 'При повторе отправятся те же данные. Баллы за один прогноз спишутся один раз.'
        : 'После подтверждения изменить прогноз будет нельзя.'}</small>
      <div className="prediction-controls">
        {!pending && <button className="button button-secondary" onClick={onEdit} type="button">Изменить</button>}
        <button className="button button-primary" type="button" disabled={busy} onClick={onConfirm}>
          {busy ? 'Отправляем…' : pending ? 'Повторить отправку' : 'Подтвердить прогноз'}
        </button>
      </div>
    </section>
  )
}
