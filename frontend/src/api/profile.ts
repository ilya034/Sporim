import { ApiRequestError, isDemoMode, parseApiError } from './auth'
import { sessionHeaders } from './predictions'
import type {
  EventCategory,
  LeaderboardItem,
  MyPredictionItem,
  UpdateMyProfileRequest,
  UserProfile,
} from '../types'

const baseUrl = () =>
  (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')

const demoLeaderboardData: Array<LeaderboardItem & { categories: EventCategory[]; createdAt: string; totalPredictions: number; brierScore: number; currentStreak: number; maxStreak: number; balance: number }> = [
  {
    rankPosition: 1,
    username: 'vanya_analyst',
    displayName: 'Ваня Аналитик',
    avatarUrl: null,
    winRate: 72.4,
    winsCount: 21,
    totalResolved: 29,
    totalPredictions: 34,
    rankCode: 'oracle',
    brierScore: 0.162,
    currentStreak: 5,
    maxStreak: 8,
    balance: 2450,
    createdAt: '2026-09-10T10:00:00Z',
    categories: ['esports', 'macro'],
  },
  {
    rankPosition: 2,
    username: 'lena_cyber',
    displayName: 'Лена',
    avatarUrl: null,
    winRate: 66.7,
    winsCount: 16,
    totalResolved: 24,
    totalPredictions: 28,
    rankCode: 'strategist',
    brierScore: 0.194,
    currentStreak: 3,
    maxStreak: 6,
    balance: 1890,
    createdAt: '2026-09-18T14:20:00Z',
    categories: ['esports', 'streamers'],
  },
  {
    rankPosition: 3,
    username: 'max_macro',
    displayName: 'Макс Экономист',
    avatarUrl: null,
    winRate: 61.9,
    winsCount: 13,
    totalResolved: 21,
    totalPredictions: 25,
    rankCode: 'strategist',
    brierScore: 0.208,
    currentStreak: 2,
    maxStreak: 5,
    balance: 1620,
    createdAt: '2026-10-02T09:15:00Z',
    categories: ['macro', 'pop_culture'],
  },
  {
    rankPosition: 4,
    username: 'dima_draft',
    displayName: 'Дима',
    avatarUrl: null,
    winRate: 55.6,
    winsCount: 10,
    totalResolved: 18,
    totalPredictions: 22,
    rankCode: 'analyst',
    brierScore: 0.241,
    currentStreak: 0,
    maxStreak: 4,
    balance: 1180,
    createdAt: '2026-10-12T17:45:00Z',
    categories: ['esports', 'student_ugc'],
  },
]

export async function fetchMyProfile(signal?: AbortSignal): Promise<UserProfile> {
  const headers = sessionHeaders()
  if (!headers) {
    throw new ApiRequestError('Войдите в аккаунт, чтобы посмотреть профиль', 401, 'UNAUTHORIZED')
  }
  const response = await fetch(`${baseUrl()}/api/v1/me`, {
    headers: { ...headers, Accept: 'application/json' },
    cache: 'no-store',
    signal,
  })
  if (response.status === 401) {
    throw new ApiRequestError('Сессия истекла. Войдите в аккаунт повторно', 401, 'UNAUTHORIZED')
  }
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось загрузить профиль')
  }
  return response.json() as Promise<UserProfile>
}

export async function updateMyProfile(payload: UpdateMyProfileRequest): Promise<UserProfile> {
  const headers = sessionHeaders()
  if (!headers) {
    throw new ApiRequestError('Войдите в аккаунт, чтобы обновить профиль', 401, 'UNAUTHORIZED')
  }
  const response = await fetch(`${baseUrl()}/api/v1/me`, {
    method: 'PATCH',
    headers: { ...headers, 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify(payload),
    signal: AbortSignal.timeout(15000),
  })
  if (response.status === 401) {
    throw new ApiRequestError('Сессия истекла. Войдите в аккаунт повторно', 401, 'UNAUTHORIZED')
  }
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось сохранить настройки профиля')
  }
  return response.json() as Promise<UserProfile>
}

export async function fetchMyPredictions(signal?: AbortSignal): Promise<MyPredictionItem[]> {
  const headers = sessionHeaders()
  if (!headers) {
    throw new ApiRequestError('Войдите в аккаунт, чтобы посмотреть историю прогнозов', 401, 'UNAUTHORIZED')
  }
  const response = await fetch(`${baseUrl()}/api/v1/predictions/my`, {
    headers: { ...headers, Accept: 'application/json' },
    cache: 'no-store',
    signal,
  })
  if (response.status === 401) {
    throw new ApiRequestError('Сессия истекла. Войдите в аккаунт повторно', 401, 'UNAUTHORIZED')
  }
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось загрузить историю прогнозов')
  }
  return response.json() as Promise<MyPredictionItem[]>
}

export async function fetchPublicProfile(
  username: string,
  portfolioMode = false,
  signal?: AbortSignal,
): Promise<UserProfile> {
  const normalized = username.trim()
  if (!normalized) {
    throw new ApiRequestError('Укажите имя пользователя', 400, 'VALIDATION_ERROR')
  }

  if (isDemoMode()) {
    const found = demoLeaderboardData.find(
      item => item.username.toLowerCase() === normalized.toLowerCase(),
    )
    if (!found) {
      throw new ApiRequestError('Игрок не найден', 404, 'USER_NOT_FOUND')
    }
    const macroFactor = portfolioMode ? (found.categories.includes('macro') ? 0.5 : 0) : 1
    const totalPredictions = Math.round(found.totalPredictions * macroFactor)
    const resolvedPredictions = Math.round(found.totalResolved * macroFactor)
    const winsCount = Math.round(found.winsCount * macroFactor)
    return {
      id: `demo-user-${found.username}`,
      username: found.username,
      displayName: found.displayName,
      avatarUrl: found.avatarUrl,
      role: 'user',
      balance: found.balance,
      createdAt: found.createdAt,
      stats: {
        totalPredictions,
        resolvedPredictions,
        winsCount,
        winRate: resolvedPredictions > 0 ? Math.round((winsCount * 1000) / resolvedPredictions) / 10 : 0,
        brierScore: resolvedPredictions > 0 ? found.brierScore : null,
        currentStreak: portfolioMode ? Math.min(found.currentStreak, winsCount) : found.currentStreak,
        maxStreak: portfolioMode ? Math.min(found.maxStreak, winsCount) : found.maxStreak,
        rankCode: found.rankCode,
      },
    }
  }

  const params = new URLSearchParams()
  if (portfolioMode) params.set('portfolioMode', 'true')
  const query = params.toString() ? `?${params}` : ''
  const response = await fetch(
    `${baseUrl()}/api/v1/users/${encodeURIComponent(normalized)}${query}`,
    { headers: { Accept: 'application/json' }, cache: 'no-store', signal },
  )
  if (response.status === 404) {
    throw new ApiRequestError('Игрок не найден', 404, 'USER_NOT_FOUND')
  }
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось загрузить профиль игрока')
  }
  return response.json() as Promise<UserProfile>
}

export async function fetchLeaderboard(
  category: EventCategory | 'all' = 'all',
  limit = 50,
  signal?: AbortSignal,
): Promise<LeaderboardItem[]> {
  if (isDemoMode()) {
    const filtered = category === 'all'
      ? demoLeaderboardData
      : demoLeaderboardData.filter(item => item.categories.includes(category))
    return filtered.slice(0, limit).map((item, index) => ({
      rankPosition: index + 1,
      username: item.username,
      displayName: item.displayName,
      avatarUrl: item.avatarUrl,
      winRate: item.winRate,
      winsCount: item.winsCount,
      totalResolved: item.totalResolved,
      rankCode: item.rankCode,
    }))
  }

  const params = new URLSearchParams()
  if (category !== 'all') params.set('category', category)
  if (limit) params.set('limit', String(limit))
  const response = await fetch(`${baseUrl()}/api/v1/leaderboard?${params}`, {
    headers: { Accept: 'application/json' },
    cache: 'no-store',
    signal,
  })
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось загрузить таблицу лидеров')
  }
  return response.json() as Promise<LeaderboardItem[]>
}
