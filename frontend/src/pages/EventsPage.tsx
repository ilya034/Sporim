import { useEffect, useState } from 'react'
import { getEvents } from '../api/events'
import { EventCard } from '../components/EventCard'
import { EventCardSkeleton } from '../components/EventCardSkeleton'
import { FilterBar } from '../components/FilterBar'
import { HeroProof } from '../components/HeroProof'
import { Icon } from '../components/Icon'
import type { EventCatalogResponse, EventFilters } from '../types'

const initialFilters: EventFilters = {
  search: '',
  category: 'all',
  onlyActive: false,
}

export function EventsPage() {
  const [query, setQuery] = useState({ filters: initialFilters, page: 1 })
  const { filters, page } = query
  const [catalog, setCatalog] = useState<EventCatalogResponse | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [requestKey, setRequestKey] = useState(0)
  const events = catalog?.items ?? []

  function changeFilters(nextFilters: EventFilters) {
    setIsLoading(true)
    setQuery({ filters: nextFilters, page: 1 })
  }

  function changePage(nextPage: number) {
    setIsLoading(true)
    setQuery({ filters, page: nextPage })
  }

  useEffect(() => {
    let ignore = false
    const controller = new AbortController()

    async function loadEvents() {
      setIsLoading(true)
      setError(null)
      try {
        const response = await getEvents(query.filters, query.page, controller.signal)
        if (!ignore) setCatalog(response)
      } catch (requestError) {
        if (!ignore) {
          setError(
            requestError instanceof Error
              ? requestError.message
              : 'Не удалось загрузить события',
          )
        }
      } finally {
        if (!ignore) setIsLoading(false)
      }
    }

    void loadEvents()
    return () => {
      ignore = true
      controller.abort()
    }
  }, [query, requestKey])

  return (
    <>
      <section className="hero">
        <div className="page-container hero-inner">
          <div className="hero-copy">
            <h1><span>Делай прогнозы.</span>{' '}Доказывай, что был прав</h1>
            <p>
              Выбирай исход события, фиксируй мнение и делись пруфом с
              точным временем прогноза
            </p>
            <div className="hero-actions">
              <a className="button button-primary" href="#events">Выбрать событие <Icon name="arrow-right" /></a>
              <span>Проверь свою интуицию</span>
            </div>
          </div>
          <HeroProof />
        </div>
      </section>

      <section className="page-container catalog-section" id="events" aria-labelledby="events-title">
        <div className="section-heading">
          <div>
            <h2 id="events-title">События</h2>
          </div>
          {!isLoading && !error && (
            <span className="result-count" role="status">Найдено: {catalog?.total ?? 0}</span>
          )}
        </div>

        <FilterBar filters={filters} onChange={changeFilters} />

        {isLoading && (
          <div className="events-grid" aria-label="Загрузка событий">
            {Array.from({ length: 6 }, (_, index) => (
              <EventCardSkeleton key={index} />
            ))}
          </div>
        )}

        {!isLoading && error && (
          <div className="message-state" role="alert">
            <span className="message-icon">!</span>
            <h2>События не загрузились</h2>
            <p>{error}</p>
            <button
              className="button button-primary"
              type="button"
              onClick={() => setRequestKey((value) => value + 1)}
            >
              Повторить
            </button>
          </div>
        )}

        {!isLoading && !error && events.length > 0 && (
          <div className="events-grid">
            {events.map((event) => (
              <EventCard event={event} key={event.id} />
            ))}
          </div>
        )}

        {!isLoading && !error && events.length === 0 && (
          <div className="message-state">
            <span className="message-icon">?</span>
            <h2>Ничего не найдено</h2>
            <p>Попробуй изменить запрос или выбрать другую категорию</p>
            <button
              className="button button-secondary"
              type="button"
              onClick={() => changeFilters(initialFilters)}
            >
              Сбросить фильтры
            </button>
          </div>
        )}

        {!isLoading && !error && catalog && (catalog.total > catalog.pageSize || page > 1) && (
          <nav className="catalog-pagination" aria-label="Страницы событий">
            <button className="button button-secondary" type="button" disabled={page === 1}
              onClick={() => changePage(page - 1)}>Назад</button>
            <span role="status">Страница {page} из {Math.max(page, Math.ceil(catalog.total / catalog.pageSize))}</span>
            <button className="button button-secondary" type="button"
              disabled={page * catalog.pageSize >= catalog.total}
              onClick={() => changePage(page + 1)}>Далее</button>
          </nav>
        )}
      </section>

      <section className="how-it-works" id="how-it-works">
        <div className="page-container">
          <h2>Как это работает</h2>
          <div className="steps-grid">
            <article>
              <span>01</span>
              <h3>Выбери событие</h3>
              <p>Найди интересную тему в каталоге</p>
            </article>
            <article>
              <span>02</span>
              <h3>Зафиксируй прогноз</h3>
              <p>Выбери исход и укажи игровые баллы</p>
            </article>
            <article>
              <span>03</span>
              <h3>Получи пруф</h3>
              <p>Поделись ссылкой с точным временем</p>
            </article>
          </div>
        </div>
      </section>
    </>
  )
}
