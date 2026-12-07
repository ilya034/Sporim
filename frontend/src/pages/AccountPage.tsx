import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { getDemoWallet, getDemoPrediction, sessionHeaders } from '../api/predictions'
import { mockEvents } from '../data/mockEvents'
import { categoryLabels, formatDate } from '../utils/formatters'
import type { EventCategory, EventStatus, UserPredictionSummary } from '../types'
import './account-page.css'

interface Entry {
  eventId: string
  eventTitle: string
  eventCategory?: EventCategory
  eventStatus?: EventStatus
  prediction: UserPredictionSummary
}

interface AccountStats {
  totalPredictions: number
  resolvedPredictions: number
  winsCount: number
  winRate: number
}

interface Account {
  id: string
  displayName: string
  username?: string
  balance: number
  history: Entry[]
  stats: AccountStats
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

function summarize(history: Entry[]): AccountStats {
  const resolved = history.filter(({ prediction }) => prediction.isWin !== null)
  const winsCount = resolved.filter(({ prediction }) => prediction.isWin === true).length
  return {
    totalPredictions: history.length,
    resolvedPredictions: resolved.length,
    winsCount,
    winRate: resolved.length ? winsCount * 100 / resolved.length : 0,
  }
}

async function loadAccount(signal: AbortSignal): Promise<Account> {
  if (import.meta.env.VITE_USE_MOCK_API !== 'false') {
    const history = mockEvents.flatMap(event => {
      const prediction = getDemoPrediction(event.id) ?? event.myPrediction
      return prediction ? [{
        eventId: event.id,
        eventTitle: event.title,
        eventCategory: event.category,
        eventStatus: event.status,
        prediction,
      }] : []
    })
    return {
      id: 'demo',
      displayName: 'Демо-профиль',
      balance: getDemoWallet().balance,
      history,
      stats: summarize(history),
      isDemo: true,
    }
  }

  const headers = sessionHeaders()
  if (!headers) throw new Error('Войдите в аккаунт, чтобы посмотреть историю')
  const base = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')
  async function get(path: string) {
    const response = await fetch(base + '/api/v1/' + path, { headers, signal, cache: 'no-store' })
    if (!response.ok) throw new Error(response.status === 401 ? 'Войдите в аккаунт повторно' : 'Не удалось загрузить профиль')
    return response.json()
  }
  const [profile, history] = await Promise.all([get('me'), get('predictions/my')])
  return {
    id: profile.id,
    displayName: profile.displayName,
    username: profile.username,
    balance: profile.balance,
    history,
    stats: profile.stats ?? summarize(history),
    isDemo: false,
  }
}

function readProfileSettings(account: Account): ProfileSettingsValue {
  const defaults = { name: account.displayName, email: '', notifications: true }
  try {
    const saved = JSON.parse(localStorage.getItem('sporim.profile.' + account.id) || 'null')
    if (saved && typeof saved.name === 'string' && typeof saved.email === 'string'
      && typeof saved.notifications === 'boolean' && saved.name.trim()) {
      return { name: saved.name.trim(), email: saved.email, notifications: saved.notifications }
    }
  } catch { /* Local profile data is optional. */ }
  return defaults
}

function initials(name: string) {
  return name.trim().split(/\s+/).slice(0, 2).map(part => Array.from(part)[0] ?? '').join('').toLocaleUpperCase('ru-RU') || 'С'
}

function isResolved(entry: Entry) {
  return entry.prediction.isWin !== null
}

function predictionState(entry: Entry) {
  if (entry.prediction.canceledAt) return { label: 'Ставка отменена', tone: 'quiet' }
  if (entry.prediction.isWin === true) return { label: 'Прогноз сбылся', tone: 'win' }
  if (entry.prediction.isWin === false) return { label: 'Прогноз не сбылся', tone: 'loss' }
  if (entry.eventStatus === 'canceled') return { label: 'Событие отменено', tone: 'quiet' }
  if (entry.eventStatus === 'rejected') return { label: 'Событие закрыто', tone: 'quiet' }
  return { label: 'Ожидает результата', tone: 'pending' }
}

function ProfileSettings({ account, onSaved }: { account: Account; onSaved: (name: string) => void }) {
  const navigate = useNavigate()
  const storageKey = 'sporim.profile.' + account.id
  const [settings, setSettings] = useState(() => readProfileSettings(account))
  const [message, setMessage] = useState('')

  return <form className="profile-settings" onSubmit={event => {
    event.preventDefault()
    const name = settings.name.trim()
    if (!name) { setMessage('Введите имя'); return }
    try {
      const next = { ...settings, name }
      localStorage.setItem(storageKey, JSON.stringify(next))
      setSettings(next)
      onSaved(name)
      setMessage('Изменения сохранены на этом устройстве')
    } catch { setMessage('Не удалось сохранить изменения на этом устройстве') }
  }}>
    <h2>Личные данные</h2>
    <div className="profile-fields">
      <label>Имя<input required maxLength={80} autoComplete="nickname" value={settings.name}
        onChange={event => { setSettings({ ...settings, name: event.target.value }); setMessage('') }} /></label>
      <label>Email<input type="email" autoComplete="email" placeholder="name@example.com" value={settings.email}
        onChange={event => { setSettings({ ...settings, email: event.target.value }); setMessage('') }} /></label>
    </div>
    <label className="profile-toggle"><input type="checkbox" checked={settings.notifications}
      onChange={event => { setSettings({ ...settings, notifications: event.target.checked }); setMessage('') }} />
      Уведомления об изменениях рынков и результатах</label>
    <div className="profile-actions">
      <button className="button button-primary">Сохранить</button>
      <button type="button" className="button button-secondary" onClick={() => {
        sessionStorage.removeItem('sporim.accessToken')
        window.dispatchEvent(new Event('sporim:session-changed'))
        navigate('/')
      }}>Выйти</button>
    </div>
    {message && <p className="profile-message" role="status">{message}</p>}
    <p className="profile-local-note">Имя, email и уведомления хранятся только в этом браузере.</p>
  </form>
}

function AccountLoading() {
  return <div className="account-loading" role="status" aria-label="Загружаем личный кабинет">
    <span /><span /><span />
  </div>
}

export function AccountPage() {
  const [account, setAccount] = useState<Account | null>(null)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  const [filter, setFilter] = useState<PredictionFilter>('all')

  useEffect(() => {
    const reload = () => setAttempt(value => value + 1)
    window.addEventListener('sporim:session-changed', reload)
    const controller = new AbortController()
    setAccount(null)
    setError('')
    loadAccount(controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setAccount({ ...result, displayName: readProfileSettings(result).name })
      }
    }).catch(cause => {
      if (!controller.signal.aborted) setError(cause instanceof TypeError ? 'Нет связи с сервером' : cause.message)
    })
    return () => {
      controller.abort()
      window.removeEventListener('sporim:session-changed', reload)
    }
  }, [attempt])

  if (error) return <section className="page-container account-page">
    <div className="account-heading"><h1>Личный кабинет</h1></div>
    <div className="message-state account-error" role="alert">
      <h2>Не удалось загрузить кабинет</h2><p>{error}</p>
      <button className="button button-secondary" onClick={() => setAttempt(value => value + 1)}>Повторить загрузку</button>
    </div>
  </section>

  if (!account) return <section className="page-container account-page" aria-busy="true">
    <div className="account-heading"><h1>Личный кабинет</h1></div>
    <AccountLoading />
  </section>

  const history = [...account.history].sort((a, b) => Date.parse(b.prediction.createdAt) - Date.parse(a.prediction.createdAt))
  const resolvedCount = history.filter(isResolved).length
  const unresolvedCount = history.length - resolvedCount
  const visibleHistory = history.filter(entry => filter === 'all' || (filter === 'unresolved' ? !isResolved(entry) : isResolved(entry)))
  const accuracy = account.stats.resolvedPredictions > 0 ? `${percent.format(account.stats.winRate)}%` : '—'

  return <section className="page-container account-page">
    <header className="account-heading">
      <div><h1>Личный кабинет</h1><p>Ваши прогнозы, игровой баланс и профиль.</p></div>
      <div className="account-identity">
        <span className="account-avatar" aria-hidden="true">{initials(account.displayName)}</span>
        <span className="account-identity-copy"><strong>{account.displayName}</strong>
          <span>{account.isDemo ? 'Демо-режим' : account.username ? `@${account.username}` : 'Профиль игрока'}</span>
        </span>
      </div>
    </header>

    <section className="account-overview" aria-label="Баланс и статистика">
      <Link className="account-balance" to="/wallet">
        <span>Игровой баланс</span><strong>{number.format(account.balance)} <small>б.</small></strong>
        <span className="account-balance-link">История операций</span>
      </Link>
      <dl className="account-metrics">
        <div><dt>Всего прогнозов</dt><dd>{number.format(account.stats.totalPredictions)}</dd></div>
        <div><dt>Без результата</dt><dd>{number.format(Math.max(0, account.stats.totalPredictions - account.stats.resolvedPredictions))}</dd></div>
        <div><dt>Точность</dt><dd>{accuracy}</dd><span>{number.format(account.stats.winsCount)} побед среди рассчитанных</span></div>
      </dl>
    </section>

    <section className="account-predictions" aria-labelledby="account-predictions-title">
      <div className="account-section-heading">
        <div><h2 id="account-predictions-title">Мои прогнозы</h2><p>{account.isDemo ? 'Демо-пример · ' : ''}Каждый прогноз сохраняет исход и время фиксации.</p></div>
        <Link className="button button-secondary account-events-link" to="/">Выбрать событие</Link>
      </div>
      <div className="account-list-toolbar">
        <div className="account-filters" role="group" aria-label="Фильтр прогнозов">
          {([
            ['all', 'Все', history.length],
            ['unresolved', 'Без результата', unresolvedCount],
            ['resolved', 'Рассчитаны', resolvedCount],
          ] as const).map(([value, label, count]) => <button key={value} type="button"
            className="account-filter" aria-pressed={filter === value} onClick={() => setFilter(value)}>
              {label}<span>{number.format(count)}</span>
            </button>)}
        </div>
        <span className="account-results-count">Показано {number.format(visibleHistory.length)} из {number.format(history.length)}</span>
      </div>

      {visibleHistory.length === 0 ? <div className="account-empty">
        <h3>{history.length === 0 ? 'Пока нет прогнозов' : 'В этой группе пока пусто'}</h3>
        <p>{history.length === 0 ? 'Выберите матч или событие и зафиксируйте свой первый прогноз.' : 'Когда здесь появятся прогнозы, они будут доступны в этом списке.'}</p>
        {history.length === 0 && <Link className="button button-primary" to="/">Перейти к событиям</Link>}
      </div> : <div className="account-table-wrap">
        <table className="account-table">
          <thead><tr><th scope="col">Событие</th><th scope="col">Мой исход</th><th scope="col">Ставка</th><th scope="col">Зафиксирован</th><th scope="col">Статус</th></tr></thead>
          <tbody>{visibleHistory.map(entry => {
            const state = predictionState(entry)
            return <tr key={entry.prediction.id}>
              <td data-label="Событие"><span className="account-cell-label">Событие</span><Link className="account-event-title" to={'/events/' + entry.eventId}>{entry.eventTitle}</Link>
                {entry.eventCategory && <span className="account-event-category">{categoryLabels[entry.eventCategory]}</span>}</td>
              <td data-label="Мой исход"><span className="account-cell-label">Мой исход</span><span className="account-outcome">{entry.prediction.outcomeTitle}</span></td>
              <td data-label="Ставка"><span className="account-cell-label">Ставка</span><span className="account-stake">{number.format(entry.prediction.stakeAmount)} б.</span></td>
              <td data-label="Зафиксирован"><span className="account-cell-label">Зафиксирован</span><time dateTime={entry.prediction.createdAt}>{formatDate(entry.prediction.createdAt)}</time></td>
              <td data-label="Статус"><span className="account-cell-label">Статус</span><span className={`account-status account-status--${state.tone}`}>{state.label}</span></td>
            </tr>
          })}</tbody>
        </table>
      </div>}
    </section>

    <details className="account-settings">
      <summary><span>Личные данные и уведомления</span><small>Сохранение только в этом браузере</small></summary>
      <ProfileSettings key={account.id} account={account} onSaved={name => setAccount(current => current ? { ...current, displayName: name } : current)} />
    </details>
  </section>
}
