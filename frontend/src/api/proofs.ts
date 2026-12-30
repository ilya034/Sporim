import { mockEvents } from '../data/mockEvents'
import { ApiRequestError, isDemoMode, parseApiError } from './auth'
import { getDemoPredictions } from './predictions'
import type { PublicProof } from '../types'

const baseUrl = () =>
  (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')

export async function fetchProof(shortCode: string, signal?: AbortSignal): Promise<PublicProof> {
  const code = shortCode.trim()
  if (!code) {
    throw new ApiRequestError('Пруф не найден', 404, 'PROOF_NOT_FOUND')
  }

  if (isDemoMode()) {
    for (const event of mockEvents) {
      const predictions = getDemoPredictions(event)
      const match = predictions.find(item => item.shortCode === code)
      if (match) {
        return {
          shortCode: match.shortCode,
          author: {
            username: 'demo_player',
            displayName: 'Демо-профиль',
            avatarUrl: null,
            rankCode: 'novice',
            winRate: 0,
          },
          event: {
            id: event.id,
            slug: event.slug,
            title: event.title,
            category: event.category,
            status: event.status,
            eventDate: event.eventDate,
          },
          outcomeTitle: match.outcomeTitle,
          stakeAmount: match.stakeAmount,
          estimatedProbability: match.estimatedProbability ?? null,
          thesisText: match.thesisText ?? null,
          createdAt: match.createdAt,
          ogImageUrl: null,
          resolution: event.resolution,
          isWin: match.isWin ?? null,
          canceledAt: match.canceledAt ?? null,
          isDemo: true,
        }
      }
    }
    throw new ApiRequestError('Демо-пруф не найден в текущей вкладке', 404, 'PROOF_NOT_FOUND')
  }

  const response = await fetch(`${baseUrl()}/api/v1/proofs/${encodeURIComponent(code)}`, {
    headers: { Accept: 'application/json' },
    cache: 'no-store',
    signal,
  })
  if (response.status === 404) {
    throw new ApiRequestError('Пруф-ссылка не найдена', 404, 'PROOF_NOT_FOUND')
  }
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось загрузить пруф прогноза')
  }
  return response.json() as Promise<PublicProof>
}
