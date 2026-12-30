import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { isDemoMode } from '../api/auth'
import { fetchLeaderboard } from '../api/profile'
import { Icon } from '../components/Icon'
import type { EventCategory, LeaderboardItem } from '../types'
import { categoryLabels, formatInitials, formatRank } from '../utils/formatters'
import './leaderboard-page.css'

const categories: Array<EventCategory | 'all'> = [
  'all',
  'esports',
  'pop_culture',
  'streamers',
  'macro',
  'student_ugc',
]

const number = new Intl.NumberFormat('ru-RU')
const percent = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 })

export function LeaderboardPage() {
  const isDemo = isDemoMode()
  const [category, setCategory] = useState<EventCategory | 'all'>('all')
  const [items, setItems] = useState<LeaderboardItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setError('')

    fetchLeaderboard(category, 50, controller.signal)
      .then(result => {
        if (!controller.signal.aborted) setItems(result)
      })
      .catch(cause => {
        if (!controller.signal.aborted) {
          setError(cause instanceof TypeError
            ? 'Нет связи с сервером'
            : cause instanceof Error ? cause.message : 'Не удалось загрузить рейтинг')
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [category, attempt])

  return (
    <section className="page-container leaderboard-page">
      <header className="leaderboard-header">
        <div>
          <span className="eyebrow">Рейтинг игроков</span>
          <h1>Лидерборд</h1>
          <p>Точность прогнозов и количество побед среди рассчитанных событий.</p>
        </div>
        <Link className="button button-secondary" to="/">
          К событиям
          <Icon name="arrow-right" size={18} />
        </Link>
      </header>

      {isDemo && (
        <p className="wallet-demo">Демонстрационный рейтинг · тестовые участники</p>
      )}

      <div className="category-list leaderboard-categories" role="group" aria-label="Категория рейтинга">
        {categories.map(item => (
          <button
            key={item}
            type="button"
            className={`filter-chip${category === item ? ' active' : ''}`}
            aria-pressed={category === item}
            onClick={() => setCategory(item)}
          >
            {item === 'all' ? 'Все темы' : categoryLabels[item]}
          </button>
        ))}
      </div>

      {loading ? (
        <div className="leaderboard-loading" role="status" aria-label="Загружаем рейтинг">
          Загружаем таблицу лидеров…
        </div>
      ) : error ? (
        <div className="message-state" role="alert">
          <span className="message-icon">!</span>
          <h2>Рейтинг не загрузился</h2>
          <p>{error}</p>
          <button
            type="button"
            className="button button-primary"
            onClick={() => setAttempt(value => value + 1)}
          >
            Повторить
          </button>
        </div>
      ) : items.length === 0 ? (
        <div className="message-state">
          <span className="message-icon">
            <Icon name="trophy" size={26} />
          </span>
          <h2>В этой категории пока нет рассчитанных прогнозов</h2>
          <p>Когда события завершатся и будут рассчитаны, здесь появятся лидеры.</p>
          {category !== 'all' && (
            <button type="button" className="button button-secondary" onClick={() => setCategory('all')}>
              Показать общий рейтинг
            </button>
          )}
        </div>
      ) : (
        <div className="leaderboard-table-wrap">
          <table className="leaderboard-table">
            <thead>
              <tr>
                <th scope="col">Место</th>
                <th scope="col">Игрок</th>
                <th scope="col">Ранг</th>
                <th scope="col">Точность</th>
                <th scope="col">Победы / Всего</th>
              </tr>
            </thead>
            <tbody>
              {items.map(item => (
                <tr key={item.username}>
                  <td data-label="Место">
                    <span className={`leaderboard-pos leaderboard-pos--${item.rankPosition <= 3 ? item.rankPosition : 'other'}`}>
                      #{item.rankPosition}
                    </span>
                  </td>
                  <td data-label="Игрок">
                    <Link className="leaderboard-player" to={`/users/${encodeURIComponent(item.username)}`}>
                      <span className="leaderboard-avatar" aria-hidden="true">
                        {formatInitials(item.displayName)}
                      </span>
                      <span className="leaderboard-player-copy">
                        <strong>{item.displayName}</strong>
                        <small>@{item.username}</small>
                      </span>
                    </Link>
                  </td>
                  <td data-label="Ранг">
                    <span className="badge">{formatRank(item.rankCode)}</span>
                  </td>
                  <td data-label="Точность">
                    <strong className="leaderboard-winrate">{percent.format(item.winRate)}%</strong>
                  </td>
                  <td data-label="Победы / Всего" className="leaderboard-counts">
                    {number.format(item.winsCount)} / {number.format(item.totalResolved)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
