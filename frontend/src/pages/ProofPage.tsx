import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiRequestError } from '../api/auth'
import { fetchProof } from '../api/proofs'
import { Icon } from '../components/Icon'
import { ShareProofButton } from '../components/ShareProofButton'
import type { PublicProof } from '../types'
import {
  categoryLabels,
  formatDate,
  formatInitials,
  formatRank,
  statusLabels,
} from '../utils/formatters'
import './proof-page.css'

const number = new Intl.NumberFormat('ru-RU')
const percent = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 })

function proofOutcomeState(proof: PublicProof) {
  if (proof.canceledAt) return { label: 'Ставка отменена', tone: 'quiet' }
  if (proof.isWin === true) return { label: 'Прогноз сбылся', tone: 'win' }
  if (proof.isWin === false) return { label: 'Прогноз не сбылся', tone: 'loss' }
  if (proof.event.status === 'canceled') return { label: 'Событие отменено', tone: 'quiet' }
  if (proof.event.status === 'rejected') return { label: 'Событие закрыто', tone: 'quiet' }
  return { label: 'Ожидается результат', tone: 'pending' }
}

export function ProofPage() {
  const { shortCode = '' } = useParams()
  const [proof, setProof] = useState<PublicProof | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notFound, setNotFound] = useState(false)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setError('')
    setNotFound(false)
    setProof(null)

    fetchProof(shortCode, controller.signal)
      .then(result => {
        if (!controller.signal.aborted) setProof(result)
      })
      .catch(cause => {
        if (controller.signal.aborted) return
        setNotFound(cause instanceof ApiRequestError && cause.status === 404)
        setError(cause instanceof TypeError
          ? 'Нет связи с сервером'
          : cause instanceof Error ? cause.message : 'Не удалось загрузить пруф')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [shortCode, attempt])

  if (loading) {
    return (
      <section className="page-container proof-page" aria-busy="true">
        <div className="proof-skeleton" role="status" aria-label="Загружаем пруф прогноза">
          Загружаем подтверждение прогноза…
        </div>
      </section>
    )
  }

  if (error || !proof) {
    return (
      <section className="page-container proof-page">
        <div className="message-state" role="alert">
          <span className="message-icon">{notFound ? '404' : '!'}</span>
          <h1>{notFound ? 'Пруф не найден' : 'Не удалось загрузить пруф'}</h1>
          <p>{error || 'Проверьте ссылку или вернитесь к списку событий.'}</p>
          <div className="message-actions">
            <Link className="button button-primary" to="/">К событиям</Link>
            {!notFound && (
              <button
                type="button"
                className="button button-secondary"
                onClick={() => setAttempt(value => value + 1)}
              >
                Повторить
              </button>
            )}
          </div>
        </div>
      </section>
    )
  }

  const state = proofOutcomeState(proof)

  return (
    <section className="page-container proof-page">
      <Link className="back-link" to={`/events/${proof.event.id}`}>
        <Icon name="arrow-left" size={19} />
        К карточке события
      </Link>

      <article className="proof-certificate">
        <header className="proof-cert-header">
          <div className="proof-cert-stamp">
            <Icon name="check" size={16} />
            <span>
              {proof.isDemo
                ? 'Демо-пруф · локальная сессия'
                : `Пруф зафиксирован сервером · #${proof.shortCode}`}
            </span>
          </div>
          <span className={`proof-verdict proof-verdict--${state.tone}`}>{state.label}</span>
        </header>

        {proof.isDemo && (
          <p className="proof-demo-warning">
            Это демонстрационный пруф из текущей вкладки браузера. Для публичных серверных ссылок
            используется режим API (<code>VITE_USE_MOCK_API=false</code>).
          </p>
        )}

        <div className="proof-event-meta">
          <span className="badge">{categoryLabels[proof.event.category]}</span>
          <span className={`badge status-badge status-${proof.event.status}`}>
            {statusLabels[proof.event.status]}
          </span>
        </div>

        <h1 className="proof-event-title">
          <Link to={`/events/${proof.event.id}`}>{proof.event.title}</Link>
        </h1>

        <div className="proof-choice-box">
          <span className="proof-choice-label">Выбранный исход</span>
          <strong className="proof-choice-value">{proof.outcomeTitle}</strong>
          <dl className="proof-facts">
            <div>
              <dt>Ставка</dt>
              <dd>{number.format(proof.stakeAmount)} б.</dd>
            </div>
            <div>
              <dt>{proof.isDemo ? 'Время в деморежиме' : 'Серверное время фиксации'}</dt>
              <dd><time dateTime={proof.createdAt}>{formatDate(proof.createdAt)}</time></dd>
            </div>
            <div>
              <dt>Дата события</dt>
              <dd><time dateTime={proof.event.eventDate}>{formatDate(proof.event.eventDate)}</time></dd>
            </div>
            {proof.estimatedProbability != null && (
              <div>
                <dt>Оценка вероятности</dt>
                <dd>{proof.estimatedProbability}%</dd>
              </div>
            )}
          </dl>
        </div>

        {proof.thesisText && (
          <blockquote className="proof-thesis">
            <span>Аргумент автора</span>
            <p>{proof.thesisText}</p>
          </blockquote>
        )}

        {proof.canceledAt && (
          <p className="proof-canceled-note">
            Ставка была отменена <time dateTime={proof.canceledAt}>{formatDate(proof.canceledAt)}</time>.
            Исход и изначальное время фиксации сохранены для истории.
          </p>
        )}

        {proof.resolution && (
          <section className="proof-resolution">
            <h2>Официальный результат</h2>
            <p>{proof.resolution.factSummary}</p>
            <div className="proof-resolution-meta">
              <span>Зафиксировано {formatDate(proof.resolution.resolvedAt)}</span>
              {proof.resolution.sourceUrl && (
                <a className="source-link" href={proof.resolution.sourceUrl} target="_blank" rel="noreferrer">
                  Источник <Icon name="arrow-right" size={16} />
                </a>
              )}
            </div>
          </section>
        )}

        <footer className="proof-cert-footer">
          <div className="proof-author">
            <span className="proof-author-avatar" aria-hidden="true">
              {formatInitials(proof.author.displayName)}
            </span>
            <div>
              {proof.isDemo ? (
                <strong>{proof.author.displayName}</strong>
              ) : (
                <Link className="proof-author-name" to={`/users/${encodeURIComponent(proof.author.username)}`}>
                  {proof.author.displayName}
                </Link>
              )}
              <span className="proof-author-meta">
                @{proof.author.username} · {formatRank(proof.author.rankCode)} · точность{' '}
                {percent.format(proof.author.winRate)}%
              </span>
            </div>
          </div>

          <div className="proof-cert-actions">
            <ShareProofButton shortCode={proof.shortCode} label="Скопировать ссылку" />
            <Link className="button button-primary" to={`/events/${proof.event.id}`}>
              Открыть событие
            </Link>
          </div>
        </footer>
      </article>
    </section>
  )
}
