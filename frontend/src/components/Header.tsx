import { useRef, useState } from 'react'
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom'
import { Icon } from './Icon'
import { useSession } from './SessionProvider'
import { useWallet } from './WalletProvider'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/$/, '')

export function Header() {
  const { wallet, loading, isDemo } = useWallet()
  const { hasToken, user, logout } = useSession()
  const location = useLocation()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)
  const menuToggle = useRef<HTMLButtonElement>(null)

  const returnTo = encodeURIComponent(location.pathname + location.search)
  const showLogin = !isDemo && !hasToken
  const canLogout = !isDemo && hasToken
  const isStaff = !isDemo && (user?.role === 'moderator' || user?.role === 'admin')

  function handleLogout() {
    setMenuOpen(false)
    logout()
    if (location.pathname === '/account' || location.pathname === '/wallet') {
      navigate('/')
    }
  }

  return (
    <header className="site-header" onKeyDown={event => {
      if (event.key === 'Escape' && menuOpen) {
        setMenuOpen(false)
        menuToggle.current?.focus()
      }
    }}>
      <div className="header-inner">
        <Link className="logo" to="/" aria-label="СПОРИМ, на главную" onClick={() => setMenuOpen(false)}>
          <img className="logo-mark" src="/favicon.svg" width="36" height="36" alt="" />
          <span>СПОРИМ</span>
        </Link>

        <button ref={menuToggle} className="menu-toggle button button-ghost" type="button"
          aria-label={menuOpen ? 'Закрыть меню' : 'Открыть меню'}
          aria-expanded={menuOpen} aria-controls="primary-navigation"
          onClick={() => setMenuOpen(open => !open)}>
          <Icon name={menuOpen ? 'close' : 'menu'} />
        </button>
        <nav id="primary-navigation" className={`main-nav${menuOpen ? ' is-open' : ''}`}
          aria-label="Основная навигация" onClick={() => setMenuOpen(false)}>
          <NavLink to="/" end>События</NavLink>
          <NavLink to="/leaderboard">Рейтинг</NavLink>
          <NavLink to="/favorites">Избранное</NavLink>
          <NavLink to="/wallet">Кошелёк</NavLink>
          <NavLink to="/account">Личный кабинет</NavLink>
          {isStaff && (
            <a href={`${apiBaseUrl}/admin`} target="_blank" rel="noreferrer">Модерация</a>
          )}
        </nav>

        {showLogin ? (
          <Link className="button button-primary header-login" to={`/login?returnTo=${returnTo}`} onClick={() => setMenuOpen(false)}>
            Войти
          </Link>
        ) : (
          <div className="header-actions">
            <Link className="header-wallet" to="/wallet" onClick={() => setMenuOpen(false)} aria-label={wallet ? `Баланс: ${wallet.balance} игровых баллов${isDemo ? ', демо' : ''}` : 'Открыть кошелёк'}>
              <span>{isDemo ? 'Демо-баланс' : user ? `@${user.username}` : 'Игровой баланс'}</span>
              <strong>{loading ? '…' : wallet ? `${new Intl.NumberFormat('ru-RU').format(wallet.balance)} б.` : 'Кошелёк'}</strong>
            </Link>
            {canLogout && (
              <button
                type="button"
                className="button button-ghost header-logout"
                onClick={handleLogout}
                aria-label="Выйти из аккаунта"
                title="Выйти из аккаунта"
              >
                <Icon name="logout" size={18} />
                <span className="header-logout-label">Выйти</span>
              </button>
            )}
          </div>
        )}
      </div>
    </header>
  )
}
