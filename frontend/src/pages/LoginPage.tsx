import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import {
  ApiRequestError,
  isDemoMode,
  oauthLogin,
  requestEmailCode,
  saveSession,
  verifyEmailCode,
} from '../api/auth'
import { useSession } from '../components/SessionProvider'
import type { OAuthProvider } from '../types'
import './auth-page.css'

type AuthTab = 'email' | 'oauth'

function sanitizeReturnTo(raw: string | null): string {
  if (!raw || !raw.startsWith('/') || raw.startsWith('//')) return '/account'
  if (raw.startsWith('/login')) return '/account'
  return raw
}

export function LoginPage() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const { user, hasToken, logout } = useSession()
  const isDemo = isDemoMode()
  const returnTo = sanitizeReturnTo(searchParams.get('returnTo'))

  const [tab, setTab] = useState<AuthTab>('email')
  const [email, setEmail] = useState('')
  const [code, setCode] = useState('')
  const [codeSent, setCodeSent] = useState(false)
  const [cooldown, setCooldown] = useState(0)
  const [oauthHandle, setOauthHandle] = useState('')
  const [consentAccepted, setConsentAccepted] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const configuredApiUrl = import.meta.env.VITE_API_BASE_URL
  const isLocalApi = configuredApiUrl
    ? configuredApiUrl.includes('localhost') || configuredApiUrl.includes('127.0.0.1')
    : typeof window !== 'undefined' && ['localhost', '127.0.0.1'].includes(window.location.hostname)

  useEffect(() => {
    if (cooldown <= 0) return
    const timer = window.setInterval(() => {
      setCooldown(value => (value > 1 ? value - 1 : 0))
    }, 1000)
    return () => window.clearInterval(timer)
  }, [cooldown])

  async function handleRequestCode(event: FormEvent) {
    event.preventDefault()
    if (busy) return
    if (!consentAccepted) {
      setError('Подтвердите согласие на обработку персональных данных')
      return
    }
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const response = await requestEmailCode(email)
      setCodeSent(true)
      setCooldown(Math.max(1, response.cooldownSeconds || 60))
      setNotice(`Код отправлен на ${email.trim()}. Проверьте почту.`)
    } catch (cause) {
      setError(cause instanceof ApiRequestError
        ? cause.message
        : 'Нет связи с сервером. Попробуйте ещё раз')
    } finally {
      setBusy(false)
    }
  }

  async function handleVerifyCode(event: FormEvent) {
    event.preventDefault()
    if (busy) return
    setBusy(true)
    setError('')
    try {
      const response = await verifyEmailCode(email, code)
      saveSession(response.accessToken)
      navigate(returnTo, { replace: true })
    } catch (cause) {
      setError(cause instanceof ApiRequestError
        ? cause.message
        : 'Нет связи с сервером. Попробуйте ещё раз')
    } finally {
      setBusy(false)
    }
  }

  async function handleOAuth(provider: OAuthProvider, tokenOverride?: string) {
    if (busy) return
    if (!tokenOverride && !consentAccepted) {
      setError('Подтвердите согласие на обработку персональных данных')
      return
    }
    const token = (tokenOverride ?? oauthHandle).trim()
    if (!token) {
      setError('Введите логин или токен для входа через провайдер')
      return
    }
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const response = await oauthLogin(provider, token)
      saveSession(response.accessToken)
      navigate(returnTo, { replace: true })
    } catch (cause) {
      setError(cause instanceof ApiRequestError
        ? cause.message
        : 'Нет связи с сервером. Попробуйте ещё раз')
    } finally {
      setBusy(false)
    }
  }

  if (isDemo) {
    return (
      <section className="page-container auth-page">
        <div className="auth-card">
          <span className="eyebrow">Демо-режим</span>
          <h1>Вход не требуется</h1>
          <p className="auth-lead">
            Сейчас включён автономный деморежим (<code>VITE_USE_MOCK_API=true</code>).
            Вы уже можете делать демо-прогнозы и проверять баланс без авторизации.
          </p>
          <p className="auth-note">
            Чтобы подключить реальный вход через Email OTP и OAuth, задайте{' '}
            <code>VITE_USE_MOCK_API=false</code> и запустите backend API.
          </p>
          <div className="auth-actions">
            <Link className="button button-primary" to="/">К событиям</Link>
            <Link className="button button-secondary" to="/account">В кабинет</Link>
          </div>
        </div>
      </section>
    )
  }

  if (hasToken && user) {
    return (
      <section className="page-container auth-page">
        <div className="auth-card">
          <span className="eyebrow">Вы уже вошли</span>
          <h1>{user.displayName}</h1>
          <p className="auth-lead">@{user.username} · Баланс: {new Intl.NumberFormat('ru-RU').format(user.balance)} б.</p>
          <div className="auth-actions">
            <Link className="button button-primary" to={returnTo}>Продолжить</Link>
            <button type="button" className="button button-secondary" onClick={logout}>
              Выйти из аккаунта
            </button>
          </div>
        </div>
      </section>
    )
  }

  const consentCheckbox = (
    <label className="auth-consent">
      <input
        type="checkbox"
        checked={consentAccepted}
        disabled={busy}
        onChange={e => { setConsentAccepted(e.target.checked); setError('') }}
      />
      <span>
        Даю{' '}
        <Link to="/consent" target="_blank" rel="noopener noreferrer">
          согласие на обработку персональных данных
        </Link>{' '}
        и подтверждаю ознакомление с{' '}
        <Link to="/privacy" target="_blank" rel="noopener noreferrer">
          Политикой обработки персональных данных
        </Link>
      </span>
    </label>
  )

  return (
    <section className="page-container auth-page">
      <div className="auth-card">
        <span className="eyebrow">Вход в СПОРИМ</span>
        <h1>Войти в аккаунт</h1>
        <p className="auth-lead">
          При первом входе создаётся профиль и начисляется стартовый игровой баланс.
        </p>

        <div className="auth-tabs" role="tablist" aria-label="Способ входа">
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'email'}
            className="auth-tab"
            onClick={() => { setTab('email'); setError(''); setNotice('') }}
          >
            По почте (код)
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'oauth'}
            className="auth-tab"
            onClick={() => { setTab('oauth'); setError(''); setNotice('') }}
          >
            Telegram / VK
          </button>
        </div>

        {tab === 'email' ? (
          !codeSent ? (
            <form className="auth-form" onSubmit={handleRequestCode}>
              <label className="auth-field">
                Электронная почта
                <input
                  type="email"
                  required
                  autoComplete="email"
                  placeholder="name@example.com"
                  value={email}
                  disabled={busy}
                  onChange={e => { setEmail(e.target.value); setError('') }}
                />
              </label>
              {consentCheckbox}
              <button
                className="button button-primary"
                type="submit"
                disabled={busy || !email.trim() || !consentAccepted}
              >
                {busy ? 'Отправляем код…' : 'Получить код'}
              </button>
            </form>
          ) : (
            <form className="auth-form" onSubmit={handleVerifyCode}>
              <p className="auth-step-summary">
                Почта: <strong>{email.trim()}</strong>{' '}
                <button
                  type="button"
                  className="auth-inline-link"
                  onClick={() => { setCodeSent(false); setCode(''); setError(''); setNotice('') }}
                >
                  Изменить
                </button>
              </p>
              <label className="auth-field">
                Одноразовый код из письма
                <input
                  type="text"
                  inputMode="numeric"
                  autoComplete="one-time-code"
                  required
                  maxLength={12}
                  placeholder="482910"
                  value={code}
                  disabled={busy}
                  onChange={e => { setCode(e.target.value); setError('') }}
                />
              </label>
              <div className="auth-actions">
                <button className="button button-primary" type="submit" disabled={busy || !code.trim()}>
                  {busy ? 'Проверяем…' : 'Войти'}
                </button>
                <button
                  type="button"
                  className="button button-secondary"
                  disabled={busy || cooldown > 0}
                  onClick={handleRequestCode}
                >
                  {cooldown > 0 ? `Повторно через ${cooldown} с` : 'Отправить код снова'}
                </button>
              </div>
            </form>
          )
        ) : (
          <div className="auth-form">
            <label className="auth-field">
              Идентификатор / OAuth-токен (dev-режим)
              <input
                type="text"
                placeholder="vanya_analyst"
                value={oauthHandle}
                disabled={busy}
                onChange={e => { setOauthHandle(e.target.value); setError('') }}
              />
            </label>
            {consentCheckbox}
            <div className="auth-oauth-buttons">
              <button
                type="button"
                className="button button-primary"
                disabled={busy || !oauthHandle.trim() || !consentAccepted}
                onClick={() => handleOAuth('telegram')}
              >
                {busy ? 'Выполняем вход…' : 'Войти через Telegram'}
              </button>
              <button
                type="button"
                className="button button-secondary"
                disabled={busy || !oauthHandle.trim() || !consentAccepted}
                onClick={() => handleOAuth('vk')}
              >
                Войти через VK
              </button>
            </div>
          </div>
        )}

        {notice && <p className="auth-notice" role="status">{notice}</p>}
        {error && <p className="auth-error" role="alert">{error}</p>}

        {isLocalApi && (
          <details className="auth-dev-hint">
            <summary>Тестовые аккаунты для локальной разработки</summary>
            <p>
              В dev-режиме бэкенда принимается фиксированный OTP-код <code>482910</code> для{' '}
              <code>vanya@sporim.ru</code>, <code>moderator@sporim.ru</code> и{' '}
              <code>admin@sporim.ru</code>. Или быстрый вход через Telegram:
            </p>
            <div className="auth-quick-users">
              <button type="button" className="button button-ghost" disabled={busy}
                onClick={() => handleOAuth('telegram', 'vanya_analyst')}>
                Игрок (vanya_analyst)
              </button>
              <button type="button" className="button button-ghost" disabled={busy}
                onClick={() => handleOAuth('telegram', 'moderator_max')}>
                Модератор (moderator_max)
              </button>
            </div>
          </details>
        )}
      </div>
    </section>
  )
}
