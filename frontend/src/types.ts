export type EventCategory =
  | 'esports'
  | 'pop_culture'
  | 'streamers'
  | 'macro'
  | 'student_ugc'

export type EventStatus =
  | 'draft'
  | 'on_moderation'
  | 'open'
  | 'awaiting_result'
  | 'resolved'
  | 'rejected'
  | 'canceled'

export interface Outcome {
  id: string
  code: string
  title: string
  sortOrder: number
  consensusPercent: number | null
  coefficient?: number
}

export interface CancellationQuote {
  coefficient: number
  deductionPercent: 20 | 30 | 50
  refundAmount: number
}

export interface UserPredictionSummary {
  coefficient?: number
  canceledAt?: string | null
  cancellationQuote?: CancellationQuote | null
  thesisText?: string | null
  id: string
  shortCode: string
  proofUrl: string
  outcomeId: string
  outcomeTitle: string
  stakeAmount: number
  createdAt: string
  isWin?: boolean | null
  payoutAmount?: number | null
}

export interface EventCardItem {
  id: string
  slug: string
  category: EventCategory
  title: string
  descriptionSnippet: string
  status: EventStatus
  eventDate: string
  acceptUntil: string
  participantsCount: number
  outcomes: Outcome[]
  myPrediction: UserPredictionSummary | null
}

export interface EventDetails extends EventCardItem {
  myPredictions?: UserPredictionSummary[]
  description: string
  resolutionRules: string
  resolution: {
    winningOutcomeId: string
    factSummary: string
    sourceUrl: string | null
    resolvedAt: string
  } | null
}

export interface EventCatalogResponse {
  items: EventCardItem[]
  total: number
  page: number
  pageSize: number
}

export interface EventFilters {
  search: string
  category: EventCategory | 'all'
  onlyActive: boolean
}
