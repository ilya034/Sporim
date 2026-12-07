import { CancelStake } from '../components/CancelStake'
import { attemptSlot, readAttempt, PredictionRejected, type PredictionAttempt } from '../api/predictionAttempt'
import { PredictionReview } from '../components/PredictionReview'
import '../components/prediction-review.css'
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getEvent } from '../api/events'
import { acceptsPredictions, sessionHeaders, submitPrediction } from '../api/predictions'
import { EventVisual } from '../components/EventVisual'
import { Icon } from '../components/Icon'
import { useWallet } from '../components/WalletProvider'
import type { EventDetails } from '../types'
import {
  categoryLabels,
  formatCompactNumber,
  formatDate,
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
  const request = useRef<{ outcomeId: string; stake: number; key: string } | null>(null)
  const submitting = useRef(false)
  const [argumentOpen, setArgumentOpen] = useState(false)
  const [thesis, setThesis] = useState('')
  const [review, setReview] = useState<PredictionAttempt | null>(null)
  const [pending, setPending] = useState(false)
  const [slot, setSlot] = useState('')
  const [receiptBalance, setReceiptBalance] = useState<number | null>(null)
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
        setArgumentOpen(Boolean(saved.body.thesis))
        setThesis(saved.body.thesis ?? '')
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

  useEffect(() => {
    if (event?.myPrediction && slot) {
      sessionStorage.removeItem(slot)
      setReview(null)
      setPending(false)
    }
  }, [event?.myPrediction, slot])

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
  const canPredict = isOpen && !event.myPrediction
  const needsLogin = !isDemo && !sessionHeaders()

  async function handlePrediction(submitEvent: FormEvent<HTMLFormElement>) {
    submitEvent.preventDefault()
    if (submitting.current || !canPredict || needsLogin || !wallet) return
    const stake = Number(stakeInput)
    if (!acceptsPredictions(currentEvent)) {
      setDeadlinePassed(true)
      return
    }
    if (!outcomeId || !stakeInput.trim() || !Number.isSafeInteger(stake) || stake < 0) {
      setSubmissionError('Выбери исход и введи целое неотрицательное число баллов')
      return
    }
    if (stake > wallet.balance) {
      setSubmissionError('Недостаточно баллов для этой ставки')
      return
    }

    if (!slot || review) return
    if (request.current?.outcomeId !== outcomeId || request.current.stake !== stake) {
      request.current = { outcomeId, stake, key: crypto.randomUUID() }
    }
    const explanation = thesis.trim()
    setSubmissionError('')
    setReview({
      key: request.current.key,
      body: { outcomeId, stake, ...(explanation && { thesis: explanation }) },
    })
  }

  async function confirmPrediction() {
    if (!review || !slot || submitting.current || needsLogin) return
    const { outcomeId, stake } = review.body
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
    request.current = { outcomeId, stake, key: review.key }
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
      const { prediction } = await submitPrediction(currentEvent, { outcomeId, stake }, request.current.key, isDemo)
        .then(result => {
          if (!Number.isSafeInteger(result?.updatedBalance) || result.updatedBalance < 0
              || !result.prediction?.id || !Number.isFinite(Date.parse(result.prediction.createdAt))
              || typeof result.prediction.outcomeTitle !== 'string'
              || !Number.isSafeInteger(result.prediction.stakeAmount)) {
            throw new Error('Ответ сервера неполный. Повтори отправку')
          }
          setReceiptBalance(result.updatedBalance)
          return result
        })
      sessionStorage.removeItem(slot)
      setEvent({ ...currentEvent, myPrediction: prediction })
      window.dispatchEvent(new Event('sporim:wallet-changed'))
    } catch (cause) {
      if (cause instanceof PredictionRejected || isDemo) {
        sessionStorage.removeItem(slot)
        setReview(null)
        setPending(false)
        request.current = null
        if (cause instanceof PredictionRejected && cause.closed) setDeadlinePassed(true)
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

          {review && !event.myPrediction && (pending || isOpen) ? (
            <PredictionReview attempt={review} pending={pending} busy={isSubmitting}
              outcome={event.outcomes.find(item => item.id === review.body.outcomeId)?.title ?? review.body.outcomeId}
              onConfirm={confirmPrediction} onEdit={() => { setReview(null); setSubmissionError('') }} />
          ) : (
          <form onSubmit={handlePrediction}>
            <fieldset className="outcome-list prediction-outcomes" disabled={isSubmitting}>
              <legend className="prediction-legend">{canPredict ? 'Выбери исход' : 'Исходы события'}</legend>
              {event.outcomes.map((outcome, index) => {
                const isWinner = winningOutcomeId === outcome.id
                const isMine = !event.myPrediction?.canceledAt && event.myPrediction?.outcomeId === outcome.id
                const OutcomeContainer = canPredict ? 'label' : 'div'
                return (
                  <OutcomeContainer
                    className={`outcome-option ${index === 0 ? 'yes' : 'no'}${isWinner ? ' winner' : ''}${canPredict ? ' selectable' : ''}${canPredict && outcomeId === outcome.id ? ' selected' : ''}`}
                    key={outcome.id}
                  >
                    {canPredict && (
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
                      <span>{outcome.code === 'YES' ? 'Да' : 'Нет'}</span>
                      <div>
                        <h3>{outcome.title}</h3>
                        {isMine && <small>Ваш прогноз · {event.myPrediction?.stakeAmount} баллов</small>}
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

            {event.myPrediction ? (
              <div className="panel-note" role="status">
                <span>{event.myPrediction.canceledAt ? 'Ставка отменена' : 'Прогноз зафиксирован'}</span>
                {event.myPrediction.canceledAt && event.myPrediction.cancellationQuote && (
                  <small>Возвращено · {event.myPrediction.cancellationQuote.refundAmount} б.</small>
                )}
                {event.myPrediction.outcomeTitle} · {event.myPrediction.stakeAmount} б.
                {event.myPrediction.thesisText && <small>Пояснение · {event.myPrediction.thesisText}</small>}
                <small>{isDemo ? 'Время в деморежиме' : 'Серверное время'} · <time dateTime={event.myPrediction.createdAt}>
                  {new Date(event.myPrediction.createdAt).toLocaleString('ru-RU')}</time></small>
                {receiptBalance !== null ? <small>{event.myPrediction.canceledAt ? 'Баланс после отмены' : 'Баланс после отправки'} · {receiptBalance} б.</small>
                  : wallet && <small>Текущий баланс · {wallet.balance} б.</small>}
                {event.myPrediction.shortCode && (
                  <small>Код подтверждения · {event.myPrediction.shortCode}</small>
                )}
              </div>
            ) : canPredict ? (
              <fieldset className="prediction-form panel-note" disabled={isSubmitting || needsLogin || !wallet}>
                <button type="button" className="button button-secondary"
                  aria-expanded={argumentOpen} aria-controls="prediction-argument"
                  onClick={() => setArgumentOpen(open => !open)}>
                  {argumentOpen ? 'Свернуть аргумент' : thesis.trim() ? 'Показать аргумент' : 'Добавить аргумент'}
                </button>
                <div id="prediction-argument" hidden={!argumentOpen}>
                  <label htmlFor="prediction-thesis">Пояснение (необязательно, до 500 символов)</label>
                  <textarea id="prediction-thesis" value={thesis} maxLength={500}
                    onChange={change => setThesis(change.target.value)} />
                </div>
                <small>На следующем шаге можно проверить и изменить прогноз.</small>
                <label htmlFor="prediction-stake">Ставка, игровые баллы</label>
                <div className="prediction-controls">
                  <input
                    id="prediction-stake"
                    type="number"
                    min={0}
                    max={wallet?.balance}
                    step={1}
                    required
                    value={stakeInput}
                    onChange={(change) => setStakeInput(change.target.value)}
                  />
                  <button className="button button-primary" type="submit" disabled={!outcomeId}>
                    {isSubmitting ? 'Отправляем…' : 'Зафиксировать прогноз'}
                  </button>
                </div>
                <small>{needsLogin
                  ? 'Войди в аккаунт, чтобы отправить прогноз'
                  : wallet
                    ? `${isDemo ? 'Демо-баланс' : 'Доступно'} · ${wallet.balance} б. Прогноз нельзя изменить.`
                    : walletLoading ? 'Загружаем баланс…' : walletError}</small>
              </fieldset>
            ) : (
              <div className="panel-note closed">
                <span>Приём прогнозов завершён</span>
                Новые прогнозы на это событие больше не принимаются
              </div>
            )}
            {submissionError && <p className="prediction-error" role="alert">{submissionError}</p>}
          </form>
          )}
          {event.myPrediction?.cancellationQuote && !event.myPrediction.canceledAt && (
            <CancelStake event={event} prediction={event.myPrediction} isDemo={isDemo}
              canCancel={isOpen && !needsLogin} onCanceled={(prediction, balance) => {
                setEvent({ ...event, myPrediction: prediction })
                setReceiptBalance(balance)
                window.dispatchEvent(new Event('sporim:wallet-changed'))
              }} />
          )}
          {review && !event.myPrediction && (pending || isOpen) && submissionError &&
            <p className="prediction-error" role="alert">{submissionError}</p>}
        </section>

      </div>
    </div>
  )
}
