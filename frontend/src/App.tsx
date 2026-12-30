import { createBrowserRouter, RouterProvider } from 'react-router-dom'
import { FavoritesProvider } from './components/FavoritesProvider'
import { Layout } from './components/Layout'
import { AccountPage } from './pages/AccountPage'
import { EventDetailsPage } from './pages/EventDetailsPage'
import { EventsPage } from './pages/EventsPage'
import { FavoritesPage } from './pages/FavoritesPage'
import { LeaderboardPage } from './pages/LeaderboardPage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { PersonalDataConsentPage } from './pages/PersonalDataConsentPage'
import { PrivacyPolicyPage } from './pages/PrivacyPolicyPage'
import { ProofPage } from './pages/ProofPage'
import { PublicProfilePage } from './pages/PublicProfilePage'
import { WalletPage } from './pages/WalletPage'

const router = createBrowserRouter([
  {
    path: '/',
    element: <Layout />,
    children: [
      { index: true, element: <EventsPage /> },
      { path: 'events/:eventId', element: <EventDetailsPage /> },
      { path: 'p/:shortCode', element: <ProofPage /> },
      { path: 'leaderboard', element: <LeaderboardPage /> },
      { path: 'users/:username', element: <PublicProfilePage /> },
      { path: 'login', element: <LoginPage /> },
      { path: 'privacy', element: <PrivacyPolicyPage /> },
      { path: 'consent', element: <PersonalDataConsentPage /> },
      { path: 'favorites', element: <FavoritesPage /> },
      { path: 'account', element: <AccountPage /> },
      { path: 'wallet', element: <WalletPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])

export default function App() {
  return <FavoritesProvider><RouterProvider router={router} /></FavoritesProvider>
}
