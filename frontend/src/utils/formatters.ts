import type { EventCategory, EventStatus, Outcome } from '../types'

export const categoryLabels: Record<EventCategory, string> = {
  esports: 'Киберспорт',
  pop_culture: 'Поп-культура',
  streamers: 'Стримеры',
  macro: 'Экономика',
  student_ugc: 'Студенческое',
}

export const statusLabels: Record<EventStatus, string> = {
  draft: 'Черновик',
  on_moderation: 'На модерации',
  open: 'Приём открыт',
  awaiting_result: 'Ожидается результат',
  resolved: 'Завершено',
  rejected: 'Отклонено',
  canceled: 'Отменено',
}

export const rankLabels: Record<string, string> = {
  novice: 'Новичок',
  analyst: 'Аналитик',
  strategist: 'Стратег',
  oracle: 'Оракул',
  grandmaster: 'Гроссмейстер',
}

export function formatRank(rankCode?: string | null): string {
  if (!rankCode) return 'Игрок'
  return rankLabels[rankCode.toLowerCase()] ?? rankCode
}

export function formatOutcomeBadge(outcome: Pick<Outcome, 'code' | 'title'>, index: number): string {
  const code = outcome.code.trim().toUpperCase()
  if (code === 'YES') return 'Да'
  if (code === 'NO') return 'Нет'
  if (code === 'DRAW') return 'Ничья'
  if (outcome.code.trim() && outcome.code.trim().length <= 12) return outcome.code.trim()
  return `#${index + 1}`
}

export function formatDate(value: string, includeTime = true) {
  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    ...(includeTime ? { hour: '2-digit', minute: '2-digit' } : {}),
  }).format(new Date(value))
}

export function formatCompactNumber(value: number) {
  return new Intl.NumberFormat('ru-RU', {
    notation: value >= 1000 ? 'compact' : 'standard',
    maximumFractionDigits: 1,
  }).format(value)
}

export function formatInitials(name: string): string {
  return name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map(part => Array.from(part)[0] ?? '')
    .join('')
    .toLocaleUpperCase('ru-RU') || 'С'
}
