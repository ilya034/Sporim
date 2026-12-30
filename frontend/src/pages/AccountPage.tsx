import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ApiRequestError, isDemoMode } from '../api/auth'
import { getDemoPredictions, getDemoWallet } from '../api/predictions'
import { fetchMyPredictions, fetchMyProfile, updateMyProfile } from '../api/profile'
import { Icon } from '../components/Icon'
import { useSession } from '../components/SessionProvider'
import { mockEvents } from '../data/mockEvents'
import type { MyPredictionItem, UserProfile, UserRole, UserStats } from '../types'
import { categoryLabels, formatDate, formatInitials, formatRank } from '../utils/formatters'
import './account-page.css'

interface Account {
  id: string
  displayName: string
  username?: string
  role?: UserRole
  email: string
  notificationsEnabled: boolean
  balance: number
  history: MyPredictionItem[]
  stats: UserStats
  isDemo: boolean
}

interface ProfileSettingsValue {
  name: string
  email: string
  notifications: boolean
}

type PredictionFilter = 'all' | 'unresolved' | 'resolved'

const number = new Intl.NumberFormat('ru-RU')
const percent = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 })
const brierFormat = new Intl.NumberFormat('ru-RU', { minimumFractionDigits: 3, maximumFractionDigits: 3 })
const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')

function summarize(history: MyPredictionItem[]): UserStats {
  const resolved = history.filter(({ prediction }) => typeof prediction.isWin === 'boolean')
  const winsCount = resolved.filter(({ prediction }) => prediction.isWin === true).length
  return {
    totalPredictions: history.length,
    resolvedPredictions: resolved.length,
    winsCount,
    winRate: resolved.length ? (winsCount * 100) / resolved.length : 0,
    brierScore: null,
    currentStreak: 0,
    maxStreak: 0,
    rankCode: 'novice',
  }
}

function readDemoProfileSettings(defaultName: string): ProfileSettingsValue {
  const defaults = { name: defaultName, email: '', notifications: false }
  try {
    const saved = JSON.parse(localStorage.getItem('sporim.profile.demo') || 'null')
    if (saved && typeof saved.name === 'string' && typeof saved.email === 'string'
      && typeof saved.notifications === 'boolean' && saved.name.trim()) {
      return { name: saved.name.trim(), email: saved.email, notifications: saved.notifications }
    }
  } catch { /* Local profile data is optional. */ }
  return defaults
}

async function loadAccount(signal: AbortSignal): Promise<Account> {
  if (isDemoMode()) {
    const history: MyPredictionItem[] = mockEvents.flatMap(event => getDemoPredictions(event).map(prediction => ({
      eventId: event.id,
      eventTitle: event.title,
      eventSlug: event.slug,
      eventCategory: event.category,
      eventStatus: event.status,
      eventDate: event.eventDate,
      prediction,
    })))
    const saved = readDemoProfileSettings('Демо-профиль')
    return {
      id: 'demo',
      displayName: saved.name,
      email: saved.email,
      notificationsEnabled: saved.notifications,
      balance: getDemoWallet().balance,
      history,
      stats: summarize(history),
      isDemo: true,
    }
  }

  const [profile, history] = await Promise.all([
    fetchMyProfile(signal),
    fetchMyPredictions(signal),
  ])
  return {
    id: profile.id,
    displayName: profile.displayName,
    username: profile.username,
    role: profile.role,
    email: profile.email ?? '',
    notificationsEnabled: profile.notificationsEnabled ?? false,
    balance: profile.balance,
    history,
    stats: profile.stats ?? summarize(history),
    isDemo: false,
  }
}

function isResolved(entry: MyPredictionItem) {
  return typeof entry.prediction.isWin === 'boolean'
}

function predictionState(entry: MyPredictionItem) {
  if (entry.prediction.canceledAt) return { label: 'Ставка отменена', tone: 'quiet' }
  if (entry.prediction.isWin === true) return { label: 'Прогноз сбылся', tone: 'win' }
  if (entry.prediction.isWin === false) return { label: 'Прогноз не сбылся', tone: 'loss' }
  if (entry.eventStatus === 'canceled') return { label: 'Событие отменено', tone: 'quiet' }
  if (entry.eventStatus === 'rejected') return { label: 'Событие закрыто', tone: 'quiet' }
  return { label: 'Ожидает результата', tone: 'pending' }
}

function ProfileSettings({
  account,
  onSaved,
}: {
  account: Account
  onSaved: (updated: { displayName: string; email: string; notificationsEnabled: boolean; profile?: UserProfile }) => void
}) {
  const [settings, setSettings] = useState<ProfileSettingsValue>(() => ({
    name: account.displayName,
    email: account.email,
    notifications: account.notificationsEnabled,
  }))
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [errorMessage, setErrorMessage] = useState('')

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const name = settings.name.trim()
    const email = settings.email.trim()
    if (!name) {
      setErrorMessage('Введите имя')
      setMessage('')
      return
    }

    if (account.isDemo) {
      try {
        const next = { ...settings, name, email }
        localStorage.setItem('sporim.profile.demo', JSON.stringify(next))
        setSettings(next)
        onSaved({ displayName: name, email, notificationsEnabled: next.notifications })
        setErrorMessage('')
        setMessage('Изменения сохранены на этом устройстве')
      } catch {
        setErrorMessage('Не удалось сохранить изменения на этом устройстве')
      }
      return
    }

    setBusy(true)
    setMessage('')
    setErrorMessage('')
    try {
      const updated = await updateMyProfile({
        displayName: name,
        email,
        notificationsEnabled: settings.notifications,
      })
      const next = {
        name: updated.displayName,
        email: updated.email ?? '',
        notifications: updated.notificationsEnabled ?? settings.notifications,
      }
      setSettings(next)
      onSaved({
        displayName: next.name,
        email: next.email,
        notificationsEnabled: next.notifications,
        profile: updated,
      })
      window.dispatchEvent(new Event('sporim:profile-changed'))
      setMessage('Настройки профиля сохранены на сервере')
    } catch (cause) {
      setErrorMessage(cause instanceof ApiRequestError
        ? cause.message
        : 'Нет связи с сервером. Не удалось сохранить настройки')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="profile-settings" onSubmit={handleSubmit}>
      <h2>Личные данные</h2>
      <div className="profile-fields">
        <label>
          Имя
          <input
            required
            maxLength={80}
            autoComplete="nickname"
            disabled={busy}
            value={settings.name}
            onChange={event => {
              setSettings({ ...settings, name: event.target.value })
              setMessage('')
              setErrorMessage('')
            }}
          />
        </label>
        <label>
          Email
          <input
            type="email"
            autoComplete="email"
            placeholder="name@example.com"
            disabled={busy}
            value={settings.email}
            onChange={event => {
              setSettings({ ...settings, email: event.target.value })
              setMessage('')
              setErrorMessage('')
            }}
          />
        </label>
      </div>
      <label className="profile-toggle">
        <input
          type="checkbox"
          disabled={busy}
          checked={settings.notifications}
          onChange={event => {
            setSettings({ ...settings, notifications: event.target.checked })
            setMessage('')
            setErrorMessage('')
          }}
        />
        Уведомления об изменениях рынков и результатах
      </label>
      <div className="profile-actions">
        <button className="button button-primary" disabled={busy}>
          {busy ? 'Сохраняем…' : 'Сохранить'}
        </button>
      </div>
      {message && <p className="profile-message" role="status">{message}</p>}
      {errorMessage && <p className="profile-error" role="alert">{errorMessage}</p>}
      <p className="profile-local-note">
        {account.isDemo
          ? 'Демо-режим: имя, email и уведомления хранятся только в этом браузере.'
          : 'Изменения синхронизируются с вашим аккаунтом на сервере.'}
      </p>
    </form>
  )
}

function AccountLoading() {
  return (
    <div className="account-loading" role="status" aria-label="Загружаем личный кабинет">
      <span /><span /><span />
    </div>
  )
}

export function AccountPage() {
  const navigate = useNavigate()
  const { logout } = useSession()
  const [account, setAccount] = useState<Account | null>(null)
  const [error, setError] = useState('')
  const [unauthorized, setUnauthorized] = useState(false)
  const [attempt, setAttempt] = useState(0)
  const [filter, setFilter] = useState<PredictionFilter>('all')

  useEffect(() => {
    const reload = () => setAttempt(value => value + 1)
    window.addEventListener('sporim:session-changed', reload)
    const controller = new AbortController()
    setAccount(null)
    setError('')
    setUnauthorized(false)
    loadAccount(controller.signal)
      .then(result => {
        if (!controller.signal.aborted) setAccount(result)
      })
      .catch(cause => {
        if (!controller.signal.aborted) {
          setUnauthorized(cause instanceof ApiRequestError && cause.status === 401)
          setError(cause instanceof TypeError ? 'Нет связи с сервером' : cause.message)
        }
      })
    return () => {
      controller.abort()
      window.removeEventListener('sporim:session-changed', reload)
    }
  }, [attempt])

  if (error) {
    return (
      <section className="page-container account-page">
        <div className="account-heading"><h1>Личный кабинет</h1></div>
        <div className="message-state account-error" role="alert">
          <h2>{unauthorized ? 'Нужен вход в аккаунт' : 'Не удалось загрузить кабинет'}</h2>
          <p>{error}</p>
          <div className="message-actions">
            {unauthorized && (
              <Link className="button button-primary" to="/login?returnTo=%2Faccount">Войти</Link>
            )}
            <button className="button button-secondary" onClick={() => setAttempt(value => value + 1)}>
              Повторить загрузку
            </button>
          </div>
        </div>
      </section>
    )
  }

  if (!account) {
    return (
      <section className="page-container account-page" aria-busy="true">
        <div className="account-heading"><h1>Личный кабинет</h1></div>
        <AccountLoading />
      </section>
    )
  }

  const history = [...account.history].sort(
    (a, b) => Date.parse(b.prediction.createdAt) - Date.parse(a.prediction.createdAt),
  )
  const resolvedCount = history.filter(isResolved).length
  const unresolvedCount = history.length - resolvedCount
  const visibleHistory = history.filter(
    entry => filter === 'all' || (filter === 'unresolved' ? !isResolved(entry) : isResolved(entry)),
  )
  const accuracy = account.stats.resolvedPredictions > 0
    ? `${percent.format(account.stats.winRate)}%`
    : '—'
  const isStaff = !account.isDemo && (account.role === 'moderator' || account.role === 'admin')

  return (
    <section className="page-container account-page">
      <header className="account-heading">
        <div>
          <h1>Личный кабинет</h1>
          <p>Ваши прогнозы, игровой баланс и настройки профиля.</p>
        </div>
        <div className="account-heading-actions">
          <div className="account-identity">
            <span className="account-avatar" aria-hidden="true">{formatInitials(account.displayName)}</span>
            <span className="account-identity-copy">
              <strong>{account.displayName}</strong>
              <span>
                {account.isDemo ? (
                  'Демо-режим'
                ) : account.username ? (
                  <Link className="account-public-link" to={`/users/${encodeURIComponent(account.username)}`}>
                    @{account.username} · {formatRank(account.stats.rankCode)}
                  </Link>
                ) : (
                  formatRank(account.stats.rankCode)
                )}
              </span>
            </span>
          </div>
          {!account.isDemo && (
            <button
              type="button"
              className="button button-ghost account-logout"
              onClick={() => {
                logout()
                navigate('/')
              }}
            >
              <Icon name="logout" size={18} />
              Выйти
            </button>
          )}
        </div>
      </header>

      <section className="account-overview" aria-label="Баланс и статистика">
        <Link className="account-balance" to="/wallet">
          <span>Игровой баланс</span>
          <strong>{number.format(account.balance)} <small>б.</small></strong>
          <span className="account-balance-link">История операций</span>
        </Link>
        <dl className="account-metrics">
          <div>
            <dt>Всего прогнозов</dt>
            <dd>{number.format(account.stats.totalPredictions)}</dd>
            <span>Без результата: {number.format(Math.max(0, account.stats.totalPredictions - account.stats.resolvedPredictions))}</span>
          </div>
          <div>
            <dt>Точность</dt>
            <dd>{accuracy}</dd>
            <span>{number.format(account.stats.winsCount)} побед из {number.format(account.stats.resolvedPredictions)}</span>
          </div>
          <div>
            <dt>Серия / Brier</dt>
            <dd>{number.format(account.stats.currentStreak)} / {number.format(account.stats.maxStreak)}</dd>
            <span>
              {account.stats.brierScore != null
                ? `Brier Score: ${brierFormat.format(account.stats.brierScore)}`
                : `Ранг: ${formatRank(account.stats.rankCode)}`}
            </span>
          </div>
        </dl>
      </section>

      {isStaff && (
        <div className="account-staff-banner">
          <span>У вас есть доступ к панели модерации событий и расчёту исходов.</span>
          <a className="button button-secondary" href={`${apiBaseUrl}/admin`} target="_blank" rel="noreferrer">
            Открыть /admin
          </a>
        </div>
      )}

      <section className="account-predictions" aria-labelledby="account-predictions-title">
        <div className="account-section-heading">
          <div>
            <h2 id="account-predictions-title">Мои прогнозы</h2>
            <p>{account.isDemo ? 'Демо-пример · ' : ''}Каждый прогноз сохраняет исход и время фиксации.</p>
          </div>
          <Link className="button button-secondary account-events-link" to="/">Выбрать событие</Link>
        </div>
        <div className="account-list-toolbar">
          <div className="account-filters" role="group" aria-label="Фильтр прогнозов">
            {([
              ['all', 'Все', history.length],
              ['unresolved', 'Без результата', unresolvedCount],
              ['resolved', 'Рассчитаны', resolvedCount],
            ] as const).map(([value, label, count]) => (
              <button
                key={value}
                type="button"
                className="account-filter"
                aria-pressed={filter === value}
                onClick={() => setFilter(value)}
              >
                {label}<span>{number.format(count)}</span>
              </button>
            ))}
          </div>
          <span className="account-results-count">
            Показано {number.format(visibleHistory.length)} из {number.format(history.length)}
          </span>
        </div>

        {visibleHistory.length === 0 ? (
          <div className="account-empty">
            <h3>{history.length === 0 ? 'Пока нет прогнозов' : 'В этой группе пока пусто'}</h3>
            <p>
              {history.length === 0
                ? 'Выберите матч или событие и зафиксируйте свой первый прогноз.'
                : 'Когда здесь появятся прогнозы, они будут доступны в этом списке.'}
            </p>
            {history.length === 0 && <Link className="button button-primary" to="/">Перейти к событиям</Link>}
          </div>
        ) : (
          <div className="account-table-wrap">
            <table className="account-table">
              <thead>
                <tr>
                  <th scope="col">Событие</th>
                  <th scope="col">Мой исход</th>
                  <th scope="col">Ставка</th>
                  <th scope="col">Зафиксирован</th>
                  <th scope="col">Статус</th>
                  <th scope="col">Пруф</th>
                </tr>
              </thead>
              <tbody>
                {visibleHistory.map(entry => {
                  const state = predictionState(entry)
                  return (
                    <tr key={entry.prediction.id}>
                      <td data-label="Событие">
                        <span className="account-cell-label">Событие</span>
                        <Link className="account-event-title" to={'/events/' + entry.eventId}>
                          {entry.eventTitle}
                        </Link>
                        {entry.eventCategory && (
                          <span className="account-event-category">{categoryLabels[entry.eventCategory]}</span>
                        )}
                      </td>
                      <td data-label="Мой исход">
                        <span className="account-cell-label">Мой исход</span>
                        <span className="account-outcome">{entry.prediction.outcomeTitle}</span>
                      </td>
                      <td data-label="Ставка">
                        <span className="account-cell-label">Ставка</span>
                        <span className="account-stake">{number.format(entry.prediction.stakeAmount)} б.</span>
                      </td>
                      <td data-label="Зафиксирован">
                        <span className="account-cell-label">Зафиксирован</span>
                        <time dateTime={entry.prediction.createdAt}>{formatDate(entry.prediction.createdAt)}</time>
                      </td>
                      <td data-label="Статус">
                        <span className="account-cell-label">Статус</span>
                        <span className={`account-status account-status--${state.tone}`}>{state.label}</span>
                      </td>
                      <td data-label="Пруф">
                        <span className="account-cell-label">Пруф</span>
                        {entry.prediction.shortCode ? (
                          <Link
                            className="account-proof-link"
                            to={`/p/${encodeURIComponent(entry.prediction.shortCode)}`}
                          >
                            Открыть пруф
                          </Link>
                        ) : (
                          <span className="account-proof-empty">—</span>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <details className="account-settings">
        <summary>
          <span>Личные данные и уведомления</span>
          <small>{account.isDemo ? 'Сохранение только в этом браузере' : 'Синхронизация с сервером'}</small>
        </summary>
        <ProfileSettings
          key={`${account.id}-${account.email}-${account.notificationsEnabled}`}
          account={account}
          onSaved={({ displayName, email, notificationsEnabled, profile }) =>
            setAccount(current => current ? {
              ...current,
              displayName,
              email,
              notificationsEnabled,
              ...(profile ? { balance: profile.balance, stats: profile.stats } : {}),
            } : current)
          }
        />
      </details>
    </section>
  )
}
