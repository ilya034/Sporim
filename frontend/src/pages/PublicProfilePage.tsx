import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiRequestError, isDemoMode } from '../api/auth'
import { fetchPublicProfile } from '../api/profile'
import { Icon } from '../components/Icon'
import type { UserProfile } from '../types'
import { formatDate, formatInitials, formatRank } from '../utils/formatters'
import './public-profile-page.css'

const number = new Intl.NumberFormat('ru-RU')
const percent = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 })
const brier = new Intl.NumberFormat('ru-RU', { minimumFractionDigits: 3, maximumFractionDigits: 3 })

export function PublicProfilePage() {
  const { username = '' } = useParams()
  const isDemo = isDemoMode()
  const [portfolioMode, setPortfolioMode] = useState(false)
  const [profile, setProfile] = useState<UserProfile | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notFound, setNotFound] = useState(false)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setError('')
    setNotFound(false)

    fetchPublicProfile(username, portfolioMode, controller.signal)
      .then(result => {
        if (!controller.signal.aborted) setProfile(result)
      })
      .catch(cause => {
        if (controller.signal.aborted) return
        setProfile(null)
        setNotFound(cause instanceof ApiRequestError && cause.status === 404)
        setError(cause instanceof TypeError
          ? 'Нет связи с сервером'
          : cause instanceof Error ? cause.message : 'Не удалось загрузить профиль игрока')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [username, portfolioMode, attempt])

  if (loading && !profile) {
    return (
      <section className="page-container public-profile-page" aria-busy="true">
        <div className="public-profile-loading" role="status">Загружаем профиль игрока…</div>
      </section>
    )
  }

  if (error || !profile) {
    return (
      <section className="page-container public-profile-page">
        <div className="message-state" role="alert">
          <span className="message-icon">{notFound ? '404' : '!'}</span>
          <h1>{notFound ? 'Игрок не найден' : 'Не удалось загрузить профиль'}</h1>
          <p>{error || 'Проверьте имя пользователя или перейдите в таблицу лидеров.'}</p>
          <div className="message-actions">
            <Link className="button button-primary" to="/leaderboard">К лидерборду</Link>
            {!notFound && (
              <button type="button" className="button button-secondary" onClick={() => setAttempt(v => v + 1)}>
                Повторить
              </button>
            )}
          </div>
        </div>
      </section>
    )
  }

  const accuracy = profile.stats.resolvedPredictions > 0
    ? `${percent.format(profile.stats.winRate)}%`
    : '—'

  return (
    <section className="page-container public-profile-page">
      <Link className="back-link" to="/leaderboard">
        <Icon name="arrow-left" size={19} />
        Таблица лидеров
      </Link>

      {isDemo && (
        <p className="wallet-demo public-profile-demo">Демонстрационный профиль · тестовые данные</p>
      )}

      <div className="public-profile-card">
        <header className="public-profile-header">
          <div className="public-profile-identity">
            <span className="public-profile-avatar" aria-hidden="true">
              {formatInitials(profile.displayName)}
            </span>
            <div>
              <div className="public-profile-badges">
                <span className="badge">{formatRank(profile.stats.rankCode)}</span>
              </div>
              <h1>{profile.displayName}</h1>
              <p className="public-profile-sub">
                @{profile.username} · на платформе с {formatDate(profile.createdAt, false)}
              </p>
            </div>
          </div>

          <label className="switch-label public-profile-portfolio">
            <input
              type="checkbox"
              checked={portfolioMode}
              disabled={loading}
              onChange={event => setPortfolioMode(event.target.checked)}
            />
            <span className="switch" aria-hidden="true" />
            Портфолио аналитика (только экономика)
          </label>
        </header>

        <dl className="public-profile-stats" aria-busy={loading}>
          <div>
            <dt>Точность</dt>
            <dd className="stat-accent">{accuracy}</dd>
            <span>{number.format(profile.stats.winsCount)} побед из {number.format(profile.stats.resolvedPredictions)}</span>
          </div>
          <div>
            <dt>Всего прогнозов</dt>
            <dd>{number.format(profile.stats.totalPredictions)}</dd>
            <span>Рассчитано: {number.format(profile.stats.resolvedPredictions)}</span>
          </div>
          <div>
            <dt>Серия побед</dt>
            <dd>{number.format(profile.stats.currentStreak)}</dd>
            <span>Максимум: {number.format(profile.stats.maxStreak)}</span>
          </div>
          <div>
            <dt>Brier Score</dt>
            <dd>{profile.stats.brierScore != null ? brier.format(profile.stats.brierScore) : '—'}</dd>
            <span>Чем ближе к 0, тем точнее калибровка</span>
          </div>
          <div>
            <dt>Игровой баланс</dt>
            <dd>{number.format(profile.balance)} <small>б.</small></dd>
            <span>Текущий счёт игрока</span>
          </div>
        </dl>
      </div>
    </section>
  )
}
