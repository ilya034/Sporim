import { StakeSummary } from './StakeSummary'
import type { PredictionAttempt } from '../api/predictionAttempt'

interface ReviewProps {
  attempt: PredictionAttempt
  balance?: number
  outcome: string
  pending: boolean
  busy: boolean
  onEdit: () => void
  onConfirm: () => void
}

export function PredictionReview({ attempt, balance, outcome, pending, busy, onEdit, onConfirm }: ReviewProps) {
  const { expectedCoefficient, stake } = attempt.body
  // При повторе запроса баллы могли уже списаться.
  const insufficient = !pending && balance !== undefined && stake > balance
  return (
    <section className="panel-note prediction-review" aria-label="Подтверждение прогноза">
      <h3>{pending ? 'Проверка отправленного прогноза' : 'Проверь свой прогноз'}</h3>
      <dl>
        <dt>Исход</dt><dd>{outcome}</dd>
        <dt>Ставка</dt><dd>{attempt.body.stake} б.</dd>
        {attempt.body.estimatedProbability !== undefined && (
          <><dt>Оценка вероятности</dt><dd>{attempt.body.estimatedProbability}%</dd></>
        )}
        {attempt.body.thesis && <><dt>Пояснение</dt><dd>{attempt.body.thesis}</dd></>}
      </dl>
      <StakeSummary stake={stake} coefficient={expectedCoefficient}
        balance={pending || insufficient ? undefined : balance} />
      {insufficient && <small role="alert" className="prediction-error">Недостаточно баллов. Измени сумму ставки.</small>}
      <small>{pending
        ? 'При повторе отправятся те же данные. Баллы за один прогноз спишутся один раз.'
        : 'После подтверждения изменить прогноз будет нельзя.'}</small>
      <div className="prediction-controls">
        {!pending && <button className="button button-secondary" onClick={onEdit} type="button">Изменить</button>}
        <button className="button button-primary" type="button" disabled={busy || (!pending && balance === undefined) || insufficient} onClick={onConfirm}>
          {busy ? 'Отправляем…' : pending ? 'Повторить отправку' : 'Подтвердить прогноз'}
        </button>
      </div>
    </section>
  )
}
