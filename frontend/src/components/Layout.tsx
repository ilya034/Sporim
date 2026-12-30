import { Link, Outlet } from 'react-router-dom'
import { Header } from './Header'
import { ScrollToTop } from './ScrollToTop'
import { SessionProvider } from './SessionProvider'
import { WalletProvider } from './WalletProvider'

export function Layout() {
  return (
    <SessionProvider>
      <WalletProvider><div className="app-shell">
        <ScrollToTop />
        <Header />
        <main>
          <Outlet />
        </main>
        <footer className="site-footer">
          <div className="footer-inner">
            <span>СПОРИМ · социальные прогнозы</span>
            <nav className="footer-links" aria-label="Правовые документы">
              <Link to="/privacy">Политика обработки ПДн</Link>
              <Link to="/consent">Согласие на обработку ПДн</Link>
            </nav>
            <span>Учебный MVP · 2026</span>
          </div>
        </footer>
      </div></WalletProvider>
    </SessionProvider>
  )
}
