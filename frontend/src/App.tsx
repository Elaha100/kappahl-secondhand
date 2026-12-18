import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import Registration from './Registration'
import Garments from './Garments'
import Recycling from './Recycling'
import Statistics from './Statistics'
import Categories from './Categories'
import AdminManagement from './AdminManagement'
import './App.css'

type Role = 'StoreStaff' | 'Coordinator' | 'Admin'

type User = {
  id: string
  email: string
  role: Role
  storeId: string | null
}

type Session = {
  token: string
  expiresAt: string
  user: User
}

const roleNames: Record<Role, string> = {
  StoreStaff: 'Butikspersonal',
  Coordinator: 'Samordnare',
  Admin: 'Administratör',
}

const menus: Record<Role, string[]> = {
  StoreStaff: ['Registrera plagg', 'Butikens plagg', 'Återvinning'],
  Coordinator: ['Statistik', 'Plaggöversikt', 'Kategorier och prisregler'],
  Admin: ['Användarhantering', 'Butikshantering'],
}

function App() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [session, setSession] = useState<Session | null>(null)
  const [view, setView] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    if (!session) return

    const remaining = Date.parse(session.expiresAt) - Date.now()

    const timer = window.setTimeout(() => {
      setSession(null)
      setPassword('')
      setError('Din session har gått ut. Logga in igen.')
    }, Math.max(0, remaining))

    return () => window.clearTimeout(timer)
  }, [session])

  async function login(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setLoading(true)

    try {
      const response = await fetch('/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, password }),
      })

      if (!response.ok) {
        const data = await response.json().catch(() => null)
        setError(data?.message ?? 'Inloggningen misslyckades.')
        return
      }

      const data: Session = await response.json()
      setSession(data)
      setView(menus[data.user.role][0])
      setPassword('')
    } catch {
      setError('Det går inte att nå systemet. Försök igen.')
    } finally {
      setLoading(false)
    }
  }

  function logout() {
    setSession(null)
    setPassword('')
    setError('')
  }

  if (!session) {
    return (
      <main className="login-page">
        <section className="login-card">
          <div className="brand">Second Hand Manager</div>
          <p className="subtitle">Kappahl – Second hand i butik</p>

          <h1>Logga in</h1>

          <form onSubmit={login}>
            <label htmlFor="email">E-post</label>
            <input
              id="email"
              type="email"
              value={email}
              autoComplete="username"
              onChange={event => setEmail(event.target.value)}
              required
            />

            <label htmlFor="password">Lösenord</label>
            <input
              id="password"
              type="password"
              value={password}
              autoComplete="current-password"
              onChange={event => setPassword(event.target.value)}
              required
            />

            {error && <p className="error" role="alert">{error}</p>}

            <button type="submit" disabled={loading}>
              {loading ? 'Loggar in...' : 'Logga in'}
            </button>
          </form>
        </section>
      </main>
    )
  }

  return (
    <div className="app-layout">
      <aside className="sidebar">
        <div className="brand">Second Hand Manager</div>
        <p>{roleNames[session.user.role]}</p>

        <nav aria-label="Huvudmeny">
          {menus[session.user.role].map(item => (
            <button
              key={item}
              className={view === item ? 'active' : ''}
              onClick={() => setView(item)}
            >
              {item}
            </button>
          ))}
        </nav>

        <div className="account">
          <p>{session.user.email}</p>
          <button onClick={logout}>Logga ut</button>
        </div>
      </aside>

      <main className="content">
        <h1>{view}</h1>
        <p>Du är inloggad som {roleNames[session.user.role]}.</p>
        {view === 'Registrera plagg' && session.user.role === 'StoreStaff' ? (
          <Registration token={session.token} />
        ) : (
          view === 'Butikens plagg' || view === 'Plaggöversikt' ? (
          <Garments token={session.token}
            coordinator={session.user.role === 'Coordinator'} />
        ) : (
          view === 'Återvinning' && session.user.role === 'StoreStaff' ? (
              <Recycling token={session.token} />
            ) : (
              view === 'Statistik' && session.user.role === 'Coordinator' ? (
              <Statistics token={session.token} />
            ) : (
              view === 'Kategorier och prisregler' && session.user.role === 'Coordinator' ? (
              <Categories token={session.token} />
            ) : (
              session.user.role === 'Admin' &&
(view === 'Användarhantering' || view === 'Butikshantering') ? (
  <AdminManagement
    key={view}
    token={session.token}
    view={view === 'Användarhantering' ? 'users' : 'stores'}
  />
) : (
  <section className="panel">
    Den här funktionen är under utveckling.
  </section>
)
            )
            )
            )
        )
        )}
      </main>
    </div>
  )
}

export default App
