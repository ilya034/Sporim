import { useRef, useState } from 'react'
import { Link, NavLink } from 'react-router-dom'
import { Icon } from './Icon'
import { useWallet } from './WalletProvider'

export function Header() {
  const { wallet, loading, isDemo } = useWallet()
  const [menuOpen, setMenuOpen] = useState(false)
  const menuToggle = useRef<HTMLButtonElement>(null)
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
          <NavLink to="/favorites">Избранное</NavLink>
          <NavLink to="/wallet">Кошелёк</NavLink>
          <NavLink to="/account">Личный кабинет</NavLink>
          <Link to="/#how-it-works">Как это работает</Link>
        </nav>

        <Link className="header-wallet" to="/wallet" onClick={() => setMenuOpen(false)} aria-label={wallet ? `Баланс: ${wallet.balance} игровых баллов${isDemo ? ', демо' : ''}` : 'Открыть кошелёк'}>
          <span>{isDemo ? 'Демо-баланс' : 'Игровой баланс'}</span>
          <strong>{loading ? '…' : wallet ? `${new Intl.NumberFormat('ru-RU').format(wallet.balance)} б.` : 'Кошелёк'}</strong>
        </Link>
      </div>
    </header>
  )
}
