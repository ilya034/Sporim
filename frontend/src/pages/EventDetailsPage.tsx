import { StakeSummary } from '../components/StakeSummary'
import { CancelStake } from '../components/CancelStake'
import { ShareProofButton } from '../components/ShareProofButton'
import { attemptSlot, createUuid, readAttempt, PredictionRejected, type PredictionAttempt } from '../api/predictionAttempt'
import { PredictionReview } from '../components/PredictionReview'
import '../components/prediction-review.css'
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getEvent } from '../api/events'
import { acceptsPredictions, sessionHeaders, submitPrediction } from '../api/predictions'
import { EventVisual } from '../components/EventVisual'
import { Icon } from '../components/Icon'
import { useWallet } from '../components/WalletProvider'
import type { EventDetails, UserPredictionSummary } from '../types'
import {
  categoryLabels,
  formatCompactNumber,
  formatDate,
  formatOutcomeBadge,
  statusLabels,
} from '../utils/formatters'

export function EventDetailsPage() {
  const [sessionRevision, setSessionRevision] = useState(0)
  useEffect(() => {
    const changed = () => setSessionRevision(value => value + 1)
    window.addEventListener('sporim:session-changed', changed)
    return () => window.removeEventListener('sporim:session-changed', changed)
  }, [])
  return <SessionEvent key={sessionRevision} />
}

function SessionEvent() {
  const { eventId = '' } = useParams()
  return <EventDetailsContent key={eventId} eventId={eventId} />
}

function EventDetailsContent({ eventId }: { eventId: string }) {
  const { wallet, loading: walletLoading, error: walletError, isDemo } = useWallet()
  const [outcomeId, setOutcomeId] = useState('')
  const [stakeInput, setStakeInput] = useState('100')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [submissionError, setSubmissionError] = useState('')
  const submitting = useRef(false)
  const [argumentOpen, setArgumentOpen] = useState(false)
  const [thesis, setThesis] = useState('')
  const [probabilityInput, setProbabilityInput] = useState('')
  const [review, setReview] = useState<PredictionAttempt | null>(null)
  const [pending, setPending] = useState(false)
  const [slot, setSlot] = useState('')
  const [receipt, setReceipt] = useState<{ id: string; balance: number } | null>(null)
  const [deadlinePassed, setDeadlinePassed] = useState(false)
  const [event, setEvent] = useState<EventDetails | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [requestKey, setRequestKey] = useState(0)

  useEffect(() => {
    let ignore = false
    setIsLoading(true)
    setError(null)

    attemptSlot(eventId, isDemo).then(key => {
      if (ignore) return
      const saved = readAttempt(key)
      setSlot(key)
      if (saved) {
        setReview(saved)
        setPending(true)
        setOutcomeId(saved.body.outcomeId)
        setStakeInput(String(saved.body.stake))
        setArgumentOpen(Boolean(saved.body.thesis || saved.body.estimatedProbability !== undefined))
        setThesis(saved.body.thesis ?? '')
        setProbabilityInput(
          saved.body.estimatedProbability !== undefined ? String(saved.body.estimatedProbability) : '',
        )
      }
    }).catch(() => {
      if (!ignore) setSubmissionError('Не удалось открыть хранилище вкладки для безопасного повтора')
    })

    getEvent(eventId)
      .then((response) => {
        if (!ignore) setEvent(response)
      })
      .catch((requestError: unknown) => {
        if (!ignore) {
          setError(
            requestError instanceof Error
              ? requestError.message
              : 'Не удалось загрузить событие',
          )
        }
      })
      .finally(() => {
        if (!ignore) setIsLoading(false)
      })

    return () => {
      ignore = true
    }
  }, [eventId, requestKey])

  useEffect(() => {
    if (!event || !acceptsPredictions(event)) return
    const timer = window.setInterval(() => {
      if (!acceptsPredictions(event)) setDeadlinePassed(true)
    }, 1000)
    return () => window.clearInterval(timer)
  }, [event])

  if (isLoading) {
    return (
      <div className="page-container details-loading" aria-label="Загрузка события">
        <div className="skeleton skeleton-label" />
        <div className="skeleton skeleton-details-heading" />
        <div className="details-layout">
          <div className="skeleton skeleton-details-card" />
          <div className="skeleton skeleton-details-card" />
        </div>
      </div>
    )
  }

  if (error || !event) {
    return (
      <div className="page-container detail-message">
        <div className="message-state" role="alert">
          <span className="message-icon">!</span>
          <h1>{error ?? 'Событие не найдено'}</h1>
          <p>Проверь адрес или вернись к списку событий</p>
          <div className="message-actions">
            <Link className="button button-secondary" to="/">
              Вернуться в каталог
            </Link>
            <button
              className="button button-primary"
              type="button"
              onClick={() => setRequestKey((value) => value + 1)}
            >
              Повторить
            </button>
          </div>
        </div>
      </div>
    )
  }

  const currentEvent = event
  const isOpen = !deadlinePassed && acceptsPredictions(event)
  const predictions = event.myPredictions ?? (event.myPrediction ? [event.myPrediction] : [])
  const needsLogin = !isDemo && !sessionHeaders()

  const stake = stakeInput.trim() ? Number(stakeInput) : NaN
  const expectedCoefficient = event.outcomes.find(item => item.id === outcomeId)?.coefficient
  const stakeError = !Number.isSafeInteger(stake) || stake < 0
    ? 'Введи целое число баллов от 0'
    : wallet && stake > wallet.balance ? 'Недостаточно баллов для этой ставки' : ''
  const parsedProbability = probabilityInput.trim() ? Number(probabilityInput.trim()) : undefined
  const probabilityError = parsedProbability !== undefined
    && (!Number.isSafeInteger(parsedProbability) || parsedProbability < 1 || parsedProbability > 99)
    ? 'Вероятность должна быть целым числом от 1 до 99'
    : ''

  async function handlePrediction(submitEvent: FormEvent<HTMLFormElement>) {
    submitEvent.preventDefault()
    if (submitting.current || !isOpen || needsLogin || !wallet) return
    if (!acceptsPredictions(currentEvent)) {
      setDeadlinePassed(true)
      return
    }
    if (!outcomeId || stakeError || probabilityError || !slot || review) return
    const explanation = thesis.trim()
    setSubmissionError('')
    setReview({
      key: createUuid(),
      body: {
        outcomeId,
        stake,
        expectedCoefficient,
        ...(explanation && { thesis: explanation }),
        ...(parsedProbability !== undefined && { estimatedProbability: parsedProbability }),
      },
    })
  }

  async function confirmPrediction() {
    if (!review || !slot || submitting.current || needsLogin) return
    const { stake } = review.body
    if (!pending) {
      if (!acceptsPredictions(currentEvent)) {
        setDeadlinePassed(true)
        setReview(null)
        return
      }
      if (!wallet || stake > wallet.balance) {
        setSubmissionError(wallet ? 'Недостаточно баллов для этой ставки' : 'Дождись загрузки баланса')
        setReview(null)
        return
      }
    }
    submitting.current = true
    setIsSubmitting(true)
    setSubmissionError('')
    try {
      const owner = sessionHeaders()?.Authorization
      if (slot !== await attemptSlot(eventId, isDemo) || (!isDemo && owner !== sessionHeaders()?.Authorization)) {
        throw new Error('Сессия изменилась')
      }
      sessionStorage.setItem(slot, JSON.stringify(review))
      setPending(true)
      const { prediction, updatedBalance } = await submitPrediction(currentEvent, review.body, review.key, isDemo)
      if (!Number.isSafeInteger(updatedBalance) || updatedBalance < 0
          || !prediction?.id || !Number.isFinite(Date.parse(prediction.createdAt))
          || typeof prediction.outcomeTitle !== 'string'
          || !Number.isSafeInteger(prediction.stakeAmount)) {
        throw new Error('Ответ сервера неполный. Повтори отправку')
      }
      sessionStorage.removeItem(slot)
      setReview(null)
      setPending(false)
      setThesis('')
      setProbabilityInput('')
      setArgumentOpen(false)
      updatePrediction(prediction, updatedBalance)
    } catch (cause) {
      if (cause instanceof PredictionRejected || isDemo) {
        sessionStorage.removeItem(slot)
        setReview(null)
        setPending(false)
        if (cause instanceof PredictionRejected) {
          if (cause.closed) setDeadlinePassed(true)
          if (cause.coefficientChanged) setRequestKey(value => value + 1)
        }
        window.dispatchEvent(new Event('sporim:wallet-changed'))
      }
      if (cause instanceof DOMException && cause.name === 'TimeoutError') {
        setSubmissionError('Сервер не ответил вовремя. Повтори отправку')
        return
      }
      setSubmissionError(cause instanceof TypeError
        ? 'Нет связи с сервером. Повтори отправку'
        : cause instanceof Error ? cause.message : 'Не удалось отправить прогноз')
    } finally {
      submitting.current = false
      setIsSubmitting(false)
    }
  }
  function updatePrediction(prediction: UserPredictionSummary, balance: number) {
    setRequestKey(value => value + 1)
    setReceipt({ id: prediction.id, balance })
    window.dispatchEvent(new Event('sporim:wallet-changed'))
  }

  const winningOutcomeId = event.resolution?.winningOutcomeId

  return (
    <div className="page-container event-details-page">
      <Link className="back-link" to="/">
        <Icon name="arrow-left" size={19} />
        Все события
      </Link>

      <div className="details-heading">
        <div>
          <div className="card-badges">
            <span className="badge">{categoryLabels[event.category]}</span>
            <span className={`badge status-badge status-${event.status}`}>
              {statusLabels[event.status]}
            </span>
          </div>
          <h1>{event.title}</h1>
          <p>{event.description}</p>
        </div>
        <EventVisual category={event.category} />
      </div>

      <div className="event-facts">
        <div>
          <Icon name="clock" />
          <span>Приём прогнозов</span>
          <strong>{isOpen ? `до ${formatDate(event.acceptUntil)}` : 'завершён'}</strong>
        </div>
        <div>
          <Icon name="calendar" />
          <span>Дата события</span>
          <strong>{formatDate(event.eventDate)}</strong>
        </div>
        <div>
          <Icon name="users" />
          <span>Участников</span>
          <strong>{formatCompactNumber(event.participantsCount)}</strong>
        </div>
      </div>

      <div className="details-layout">
        <aside className="details-sidebar">
          <section className="detail-panel">
            <h2>Как определится результат</h2>
            <p>{event.resolutionRules}</p>
          </section>

          {event.resolution && (
            <section className="detail-panel resolution-panel">
              <h2>Событие завершено</h2>
              <p>{event.resolution.factSummary}</p>
              <span className="resolution-date">
                Зафиксировано {formatDate(event.resolution.resolvedAt)}
              </span>
              {event.resolution.sourceUrl && (
                <a className="source-link" href={event.resolution.sourceUrl} target="_blank" rel="noreferrer">
                  Открыть источник <Icon name="arrow-right" size={17} />
                </a>
              )}
            </section>
          )}
        </aside>
        <section className="detail-panel outcomes-panel">
          <div className="panel-heading">
            <h2>Варианты исхода</h2>
            <p className="section-caption">Мнение участников</p>
          </div>

          {review && (pending || isOpen) ? (
            <PredictionReview balance={wallet?.balance} attempt={review} pending={pending} busy={isSubmitting}
              outcome={event.outcomes.find(item => item.id === review.body.outcomeId)?.title ?? review.body.outcomeId}
              onConfirm={confirmPrediction} onEdit={() => { setReview(null); setSubmissionError('') }} />
          ) : (
          <form onSubmit={handlePrediction}>
            <fieldset className="outcome-list prediction-outcomes" disabled={isSubmitting}>
              <legend className="prediction-legend">{isOpen ? 'Выбери исход' : 'Исходы события'}</legend>
              {event.outcomes.map((outcome, index) => {
                const isWinner = winningOutcomeId === outcome.id
                const isMine = predictions.some(item => !item.canceledAt && item.outcomeId === outcome.id)
                const OutcomeContainer = isOpen ? 'label' : 'div'
                return (
                  <OutcomeContainer
                    className={`outcome-option ${index === 0 ? 'yes' : 'no'}${isWinner ? ' winner' : ''}${isOpen ? ' selectable' : ''}${isOpen && outcomeId === outcome.id ? ' selected' : ''}`}
                    key={outcome.id}
                  >
                    {isOpen && (
                      <input
                        type="radio"
                        name="prediction-outcome"
                        value={outcome.id}
                        checked={outcomeId === outcome.id}
                        onChange={() => setOutcomeId(outcome.id)}
                        aria-label={outcome.title}
                        required
                      />
                    )}
                    <div className="outcome-title">
                      <span>{formatOutcomeBadge(outcome, index)}</span>
                      <div>
                        <h3>{outcome.title}</h3>
                        {isOpen && outcome.coefficient !== undefined && (
                          <small>Коэффициент {outcome.coefficient.toLocaleString('ru-RU', { minimumFractionDigits: 2 })}</small>
                        )}
                        {isMine && <small>Есть активный прогноз</small>}
                        {isWinner && <small><Icon name="check" size={15} /> Победивший исход</small>}
                      </div>
                      <strong>{outcome.consensusPercent ?? 0}%</strong>
                    </div>
                    <div className="consensus-track">
                      <span style={{ width: `${outcome.consensusPercent ?? 0}%` }} />
                    </div>
                  </OutcomeContainer>
                )
              })}
            </fieldset>

            {isOpen ? (
              needsLogin ? (
                <div className="panel-note">
                  <span>Нужен вход в аккаунт</span>
                  <p>Войдите, чтобы зафиксировать прогноз, ставку и получить публичную пруф-ссылку.</p>
                  <Link
                    className="button button-primary"
                    to={`/login?returnTo=${encodeURIComponent(`/events/${event.id}`)}`}
                  >
                    Войти, чтобы сделать прогноз
                  </Link>
                </div>
              ) : (
              <fieldset className="prediction-form panel-note" disabled={isSubmitting || !wallet}>
                <button type="button" className="button button-secondary"
                  aria-expanded={argumentOpen} aria-controls="prediction-argument"
                  onClick={() => setArgumentOpen(open => !open)}>
                  {argumentOpen
                    ? 'Свернуть аргумент и вероятность'
                    : thesis.trim() || probabilityInput.trim()
                      ? 'Показать аргумент и вероятность'
                      : 'Добавить аргумент / вероятность'}
                </button>
                <div id="prediction-argument" hidden={!argumentOpen}>
                  <label htmlFor="prediction-thesis">Пояснение (необязательно, до 500 символов)</label>
                  <textarea id="prediction-thesis" value={thesis} maxLength={500}
                    onChange={change => setThesis(change.target.value)} />
                  <label htmlFor="prediction-probability">Оценка вероятности в % (1–99, для Brier Score, необязательно)</label>
                  <input
                    id="prediction-probability"
                    type="number"
                    inputMode="numeric"
                    min={1}
                    max={99}
                    step={1}
                    placeholder="Например, 70"
                    value={probabilityInput}
                    aria-invalid={Boolean(probabilityError)}
                    onChange={change => setProbabilityInput(change.target.value)}
                  />
                  {probabilityError && <small className="prediction-error">{probabilityError}</small>}
                </div>
                <div className="stake-label">
                  <label htmlFor="prediction-stake">{predictions.length ? 'Новая ставка' : 'Ставка'}, игровые баллы</label>
                  <small>{wallet
                    ? `${isDemo ? 'Демо-баланс' : 'Доступно'} · ${wallet.balance.toLocaleString('ru-RU')} б.`
                    : walletLoading ? 'Загружаем баланс…' : walletError}</small>
                </div>
                <div className="prediction-controls">
                  <input
                    id="prediction-stake"
                    type="number"
                    inputMode="numeric"
                    min={0}
                    max={wallet?.balance}
                    step={1}
                    required
                    value={stakeInput}
                    aria-invalid={Boolean(stakeError)}
                    aria-describedby="stake-feedback"
                    onChange={(change) => setStakeInput(change.target.value)}
                  />
                </div>
                <div className="stake-presets" role="group" aria-label="Быстрый выбор суммы в баллах">
                  {[50, 100, 250, 500].map(amount => (
                    <button type="button" className="button button-secondary" key={amount}
                      disabled={!wallet || amount > wallet.balance}
                      aria-pressed={stake === amount && !stakeError}
                      onClick={() => setStakeInput(String(amount))}>
                      {amount}
                    </button>
                  ))}
                </div>
                <div id="stake-feedback" role="status" aria-atomic="true">
                  {wallet && (stakeError
                    ? <small className="prediction-error">{stakeError}</small>
                    : <>
                      {!outcomeId && <small>Выбери исход, чтобы увидеть возможную выплату</small>}
                      <StakeSummary stake={stake} coefficient={expectedCoefficient} balance={wallet.balance} />
                    </>)}
                </div>
                <button className="button button-primary" type="submit" disabled={!outcomeId || !!stakeError || !!probabilityError || !slot}>
                  Проверить прогноз
                </button>
              </fieldset>
              )
            ) : (
              <div className="panel-note closed">
                <span>Приём прогнозов завершён</span>
                Новые прогнозы на это событие больше не принимаются
              </div>
            )}
            {submissionError && <p className="prediction-error" role="alert">{submissionError}</p>}
          </form>
          )}
          {predictions.length > 0 && (
            <section aria-label="Мои ставки">
              <h3>Мои ставки</h3>
              {predictions.map(prediction => (
                <div key={prediction.id}>
                  <div className="panel-note" role="status">
                    <span>{prediction.canceledAt ? 'Ставка отменена' : 'Прогноз зафиксирован'}</span>
                    {prediction.canceledAt && prediction.cancellationQuote && (
                      <small>Возвращено · {prediction.cancellationQuote.refundAmount} б.</small>
                    )}
                    {prediction.outcomeTitle} · {prediction.stakeAmount} б.
                    {prediction.coefficient !== undefined && (
                      <small>Коэффициент ставки · {prediction.coefficient.toLocaleString('ru-RU', { minimumFractionDigits: 2 })}</small>
                    )}
                    {prediction.isWin === true && prediction.payoutAmount != null && (
                      <small>Выплачено · {prediction.payoutAmount} б.</small>
                    )}
                    {prediction.estimatedProbability != null && (
                      <small>Оценка вероятности · {prediction.estimatedProbability}%</small>
                    )}
                    {prediction.thesisText && <small>Пояснение · {prediction.thesisText}</small>}
                    <small>{isDemo ? 'Время в деморежиме' : 'Серверное время'} · <time dateTime={prediction.createdAt}>
                      {new Date(prediction.createdAt).toLocaleString('ru-RU')}</time></small>
                    {receipt?.id === prediction.id ? <small>{prediction.canceledAt ? 'Баланс после отмены' : 'Баланс после отправки'} · {receipt.balance} б.</small>
                      : null}
                    {prediction.shortCode && (
                      <div className="prediction-proof-actions">
                        <Link
                          className="button button-secondary button-compact"
                          to={`/p/${encodeURIComponent(prediction.shortCode)}`}
                        >
                          Открыть пруф
                        </Link>
                        <ShareProofButton shortCode={prediction.shortCode} compact />
                      </div>
                    )}
                  </div>
                  {prediction.cancellationQuote && !prediction.canceledAt && (
                    <CancelStake event={event} prediction={prediction} isDemo={isDemo}
                      canCancel={isOpen && !needsLogin} onCanceled={updatePrediction} />
                  )}
                </div>
              ))}
            </section>
          )}
          {review && (pending || isOpen) && submissionError &&
            <p className="prediction-error" role="alert">{submissionError}</p>}
        </section>

      </div>
    </div>
  )
}
