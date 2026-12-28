import type {
  ApiErrorPayload,
  AuthSessionResponse,
  EmailRequestCodeResponse,
  OAuthProvider,
} from '../types'

const TOKEN_STORAGE_KEY = 'sporim.accessToken'

const baseUrl = () =>
  (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')

export const isDemoMode = () => import.meta.env.VITE_USE_MOCK_API !== 'false'

export class ApiRequestError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly code?: string,
    public readonly fieldErrors?: Record<string, string[]> | null,
  ) {
    super(message)
  }
}

export async function parseApiError(response: Response, fallback: string): Promise<ApiRequestError> {
  const payload = (await response.json().catch(() => null)) as ApiErrorPayload | null
  const firstFieldError = payload?.fieldErrors
    ? Object.values(payload.fieldErrors).flat().find(Boolean)
    : undefined
  const message = firstFieldError || payload?.message || fallback
  return new ApiRequestError(message, response.status, payload?.code, payload?.fieldErrors)
}

export function getAccessToken(): string | null {
  return typeof sessionStorage !== 'undefined' ? sessionStorage.getItem(TOKEN_STORAGE_KEY) : null
}

export function saveSession(accessToken: string): void {
  if (typeof sessionStorage !== 'undefined') {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, accessToken)
  }
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new Event('sporim:session-changed'))
  }
}

export function clearSession(): void {
  if (typeof sessionStorage !== 'undefined') {
    sessionStorage.removeItem(TOKEN_STORAGE_KEY)
  }
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new Event('sporim:session-changed'))
  }
}

export async function requestEmailCode(email: string): Promise<EmailRequestCodeResponse> {
  const normalized = email.trim()
  if (!normalized) throw new ApiRequestError('Введите адрес электронной почты', 400, 'VALIDATION_ERROR')

  const response = await fetch(`${baseUrl()}/api/v1/auth/email/request-code`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify({ email: normalized }),
    signal: AbortSignal.timeout(15000),
  })
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось отправить код на почту')
  }
  return response.json() as Promise<EmailRequestCodeResponse>
}

export async function verifyEmailCode(email: string, code: string): Promise<AuthSessionResponse> {
  const normalizedEmail = email.trim()
  const normalizedCode = code.trim()
  if (!normalizedEmail || !normalizedCode) {
    throw new ApiRequestError('Введите почту и код подтверждения', 400, 'VALIDATION_ERROR')
  }

  const response = await fetch(`${baseUrl()}/api/v1/auth/email/verify-code`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify({ email: normalizedEmail, code: normalizedCode }),
    signal: AbortSignal.timeout(15000),
  })
  if (!response.ok) {
    throw await parseApiError(response, 'Неверный или истёкший код подтверждения')
  }
  const result = (await response.json()) as AuthSessionResponse
  if (!result?.accessToken) {
    throw new ApiRequestError('Сервер не вернул токен доступа', 502)
  }
  return result
}

export async function oauthLogin(
  provider: OAuthProvider,
  externalAuthToken: string,
): Promise<AuthSessionResponse> {
  const token = externalAuthToken.trim()
  if (!token) {
    throw new ApiRequestError('Укажите идентификатор или токен провайдера', 400, 'VALIDATION_ERROR')
  }

  const response = await fetch(`${baseUrl()}/api/v1/auth/oauth/${encodeURIComponent(provider)}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify({ externalAuthToken: token }),
    signal: AbortSignal.timeout(15000),
  })
  if (!response.ok) {
    throw await parseApiError(response, 'Не удалось выполнить вход через внешний провайдер')
  }
  const result = (await response.json()) as AuthSessionResponse
  if (!result?.accessToken) {
    throw new ApiRequestError('Сервер не вернул токен доступа', 502)
  }
  return result
}
