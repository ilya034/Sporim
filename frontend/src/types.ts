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

export type UserRole = 'user' | 'moderator' | 'admin'

export type OAuthProvider = 'telegram' | 'vk'

export interface ApiErrorPayload {
  code?: string
  message?: string
  fieldErrors?: Record<string, string[]> | null
}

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
  estimatedProbability?: number | null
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

export interface Resolution {
  winningOutcomeId: string
  factSummary: string
  sourceUrl: string | null
  resolvedAt: string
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
  resolution: Resolution | null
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

export interface UserStats {
  totalPredictions: number
  resolvedPredictions: number
  winsCount: number
  winRate: number
  brierScore?: number | null
  currentStreak: number
  maxStreak: number
  rankCode: string
}

export interface UserProfile {
  id: string
  username: string
  displayName: string
  avatarUrl?: string | null
  role: UserRole
  balance: number
  stats: UserStats
  createdAt: string
  email?: string | null
  notificationsEnabled?: boolean | null
}

export interface UpdateMyProfileRequest {
  displayName?: string
  email?: string | null
  notificationsEnabled?: boolean
}

export interface AuthSessionResponse {
  accessToken: string
  user: UserProfile
  isNewUser?: boolean
}

export interface EmailRequestCodeResponse {
  cooldownSeconds: number
}

export interface MyPredictionItem {
  prediction: UserPredictionSummary
  eventId: string
  eventTitle: string
  eventSlug?: string
  eventCategory?: EventCategory
  eventStatus?: EventStatus
  eventDate?: string
  resolution?: Resolution | null
}

export interface ProofAuthor {
  username: string
  displayName: string
  avatarUrl?: string | null
  rankCode: string
  winRate: number
}

export interface ProofEvent {
  id: string
  slug: string
  title: string
  category: EventCategory
  status: EventStatus
  eventDate: string
}

export interface PublicProof {
  shortCode: string
  author: ProofAuthor
  event: ProofEvent
  outcomeTitle: string
  stakeAmount: number
  estimatedProbability?: number | null
  thesisText?: string | null
  createdAt: string
  ogImageUrl?: string | null
  resolution?: Resolution | null
  isWin?: boolean | null
  canceledAt?: string | null
  isDemo?: boolean
}

export interface LeaderboardItem {
  rankPosition: number
  username: string
  displayName: string
  avatarUrl?: string | null
  winRate: number
  winsCount: number
  totalResolved: number
  rankCode: string
}
