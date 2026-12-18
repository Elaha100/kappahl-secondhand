import { useCallback, useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import './AdminManagement.css'

type Role = 'StoreStaff' | 'Coordinator' | 'Admin'

type Account = {
  id: string
  email: string
  role: Role
  storeId: string | null
  storeName: string | null
  isActive: boolean
}

type Store = {
  id: string
  storeNumber: string
  name: string
  isActive: boolean
}

type Props = {
  token: string
  view: 'users' | 'stores'
}

const roles: Record<Role, string> = {
  StoreStaff: 'Butikspersonal',
  Coordinator: 'Samordnare',
  Admin: 'Administratör',
}

async function request<T>(
  token: string,
  path: string,
  method = 'GET',
  body?: unknown,
): Promise<T> {
  const response = await fetch(`/api/admin/${path}`, {
    method,
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (!response.ok) {
    const error = await response.json().catch(() => null)
    throw new Error(
      error?.message ?? error?.title ?? `Åtgärden misslyckades (${response.status}).`,
    )
  }

  return response.json()
}

export default function AdminManagement({ token, view }: Props) {
  const [accounts, setAccounts] = useState<Account[]>([])
  const [stores, setStores] = useState<Store[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const [editingUser, setEditingUser] = useState<string | null>(null)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<Role>('StoreStaff')
  const [userStore, setUserStore] = useState('')

  const [editingStore, setEditingStore] = useState<string | null>(null)
  const [storeNumber, setStoreNumber] = useState('')
  const [storeName, setStoreName] = useState('')

  const fetchData = useCallback(async () => {
    const storeData = await request<Store[]>(token, 'stores')
    const accountData = view === 'users'
      ? await request<Account[]>(token, 'users')
      : []

    return { storeData, accountData }
  }, [token, view])

  useEffect(() => {
    let cancelled = false

    void fetchData()
      .then(({ storeData, accountData }) => {
        if (!cancelled) {
          setStores(storeData)
          setAccounts(accountData)
        }
      })
      .catch((e: Error) => {
        if (!cancelled) setError(e.message)
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })

    return () => {
      cancelled = true
    }
  }, [fetchData])

  async function perform(action: () => Promise<string>) {
    setBusy(true)
    setError('')
    setSuccess('')

    try {
      const message = await action()
      setSuccess(message)
      const data = await fetchData()
      setStores(data.storeData)
      setAccounts(data.accountData)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Något gick fel.')
    } finally {
      setBusy(false)
    }
  }

  function resetUser() {
    setEditingUser(null)
    setEmail('')
    setPassword('')
    setRole('StoreStaff')
    setUserStore('')
  }

  function editUser(account: Account) {
    setEditingUser(account.id)
    setEmail(account.email)
    setPassword('')
    setRole(account.role)
    setUserStore(account.storeId ?? '')
    setError('')
    setSuccess('')
    document.getElementById('admin-user-form')
      ?.scrollIntoView({ behavior: 'smooth' })
  }

  function saveUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const data = {
      email: email.trim(),
      role,
      storeId: role === 'StoreStaff' ? userStore || null : null,
    }

    void perform(async () => {
      if (editingUser) {
        await request(token, `users/${editingUser}`, 'PUT', data)
        resetUser()
        return 'Användarkontot har uppdaterats.'
      }

      await request(token, 'users', 'POST', { ...data, password })
      resetUser()
      return 'Användarkontot har skapats.'
    })
  }

  function deactivateUser(account: Account) {
    if (!window.confirm(`Vill du inaktivera ${account.email}?`)) return

    void perform(async () => {
      await request(token, `users/${account.id}/deactivate`, 'POST')

      if (editingUser === account.id) resetUser()

      return 'Kontot har inaktiverats. Tidigare historik finns kvar.'
    })
  }

  function resetStore() {
    setEditingStore(null)
    setStoreNumber('')
    setStoreName('')
  }

  function editStore(store: Store) {
    setEditingStore(store.id)
    setStoreNumber(store.storeNumber)
    setStoreName(store.name)
    setError('')
    setSuccess('')
    document.getElementById('admin-store-form')
      ?.scrollIntoView({ behavior: 'smooth' })
  }

  function saveStore(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    void perform(async () => {
      const data = {
        storeNumber: storeNumber.trim(),
        name: storeName.trim(),
      }

      if (editingStore) {
        await request(token, `stores/${editingStore}`, 'PUT', data)
        resetStore()
        return 'Butiken har uppdaterats.'
      }

      await request(token, 'stores', 'POST', data)
      resetStore()
      return 'Butiken har skapats.'
    })
  }

  function deactivateStore(store: Store) {
    if (!window.confirm(
      `Vill du inaktivera ${store.name}? Nya registreringar stoppas.`,
    )) return

    void perform(async () => {
      const result = await request<{ recyclingRequired: number }>(
        token,
        `stores/${store.id}/deactivate`,
        'POST',
      )

      if (editingStore === store.id) resetStore()

      return `Butiken har inaktiverats. ${result.recyclingRequired} osålda plagg har identifierats för återvinning.`
    })
  }

  if (loading) {
    return <section className="panel">Laddar uppgifter...</section>
  }

  return (
    <div className="admin-layout">
      {error && <div className="admin-error" role="alert">{error}</div>}
      {success && (
        <div className="admin-success" role="status">{success}</div>
      )}

      {view === 'users' ? (
        <>
          <section className="panel">
            <h2>Användarkonton</h2>
            <p>Hantera användare, behörigheter och butikstillhörighet.</p>

            <div className="garment-table-scroll">
              <table>
                <thead>
                  <tr>
                    <th>E-postadress</th>
                    <th>Roll</th>
                    <th>Butik</th>
                    <th>Status</th>
                    <th>Åtgärder</th>
                  </tr>
                </thead>
                <tbody>
                  {accounts.map(account => (
                    <tr key={account.id}>
                      <td>{account.email}</td>
                      <td>{roles[account.role]}</td>
                      <td>{account.storeName ?? '—'}</td>
                      <td>
                        <span className={account.isActive
                          ? 'admin-active' : 'admin-inactive'}>
                          {account.isActive ? 'Aktiv' : 'Inaktiv'}
                        </span>
                      </td>
                      <td>
                        <div className="admin-actions">
                          <button
                            disabled={busy}
                            onClick={() => editUser(account)}
                          >
                            Redigera
                          </button>
                          {account.isActive && (
                            <button
                              className="admin-danger"
                              disabled={busy}
                              onClick={() => deactivateUser(account)}
                            >
                              Inaktivera
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {accounts.length === 0 && <p>Inga användarkonton finns.</p>}
            </div>
          </section>

          <section className="panel" id="admin-user-form">
            <h2>{editingUser ? 'Redigera användare' : 'Skapa användare'}</h2>

            <form className="admin-form" onSubmit={saveUser}>
              <label>
                E-postadress
                <input
                  type="email"
                  required
                  value={email}
                  onChange={event => setEmail(event.target.value)}
                />
              </label>

              {!editingUser && (
                <label>
                  Lösenord
                  <input
                    type="password"
                    minLength={12}
                    required
                    autoComplete="new-password"
                    value={password}
                    onChange={event => setPassword(event.target.value)}
                  />
                  <small>Minst 12 tecken.</small>
                </label>
              )}

              <label>
                Roll
                <select
                  value={role}
                  onChange={event => {
                    setRole(event.target.value as Role)
                    setUserStore('')
                  }}
                >
                  {Object.entries(roles).map(([value, name]) => (
                    <option key={value} value={value}>{name}</option>
                  ))}
                </select>
              </label>

              {role === 'StoreStaff' && (
                <label>
                  Butik
                  <select
                    required
                    value={userStore}
                    onChange={event => setUserStore(event.target.value)}
                  >
                    <option value="">Välj butik</option>
                    {stores.filter(store => store.isActive ||
                      store.id === userStore).map(store => (
                        <option
                          key={store.id}
                          value={store.id}
                          disabled={!store.isActive}
                        >
                          {store.name}{!store.isActive ? ' (inaktiv)' : ''}
                        </option>
                    ))}
                  </select>
                </label>
              )}

              <div className="admin-actions">
                <button disabled={busy} type="submit">
                  {editingUser ? 'Spara ändringar' : 'Skapa konto'}
                </button>

                {editingUser && (
                  <button
                    className="admin-secondary"
                    type="button"
                    onClick={resetUser}
                  >
                    Avbryt
                  </button>
                )}
              </div>
            </form>
          </section>
        </>
      ) : (
        <>
          <section className="panel">
            <h2>Butiker</h2>
            <p>Hantera butikernas uppgifter och status.</p>

            <div className="garment-table-scroll">
              <table>
                <thead>
                  <tr>
                    <th>Butiksnummer</th>
                    <th>Butiksnamn</th>
                    <th>Status</th>
                    <th>Åtgärder</th>
                  </tr>
                </thead>
                <tbody>
                  {stores.map(store => (
                    <tr key={store.id}>
                      <td>{store.storeNumber}</td>
                      <td>{store.name}</td>
                      <td>
                        <span className={store.isActive
                          ? 'admin-active' : 'admin-inactive'}>
                          {store.isActive ? 'Aktiv' : 'Inaktiv'}
                        </span>
                      </td>
                      <td>
                        <div className="admin-actions">
                          <button
                            disabled={busy}
                            onClick={() => editStore(store)}
                          >
                            Redigera
                          </button>
                          {store.isActive && (
                            <button
                              className="admin-danger"
                              disabled={busy}
                              onClick={() => deactivateStore(store)}
                            >
                              Inaktivera
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {stores.length === 0 && <p>Inga butiker finns.</p>}
            </div>
          </section>

          <section className="panel" id="admin-store-form">
            <h2>{editingStore ? 'Redigera butik' : 'Skapa ny butik'}</h2>

            <form className="admin-form" onSubmit={saveStore}>
              <label>
                Butiksnummer
                <input
                  required
                  maxLength={20}
                  value={storeNumber}
                  onChange={event => setStoreNumber(event.target.value)}
                />
              </label>

              <label>
                Butiksnamn
                <input
                  required
                  maxLength={100}
                  value={storeName}
                  onChange={event => setStoreName(event.target.value)}
                />
              </label>

              <div className="admin-actions">
                <button disabled={busy} type="submit">
                  {editingStore ? 'Spara ändringar' : 'Skapa butik'}
                </button>

                {editingStore && (
                  <button
                    className="admin-secondary"
                    type="button"
                    onClick={resetStore}
                  >
                    Avbryt
                  </button>
                )}
              </div>
            </form>
          </section>
        </>
      )}
    </div>
  )
}
