import { useEffect, useState } from 'react'

type Category = {
  id: string
  name: string
  isActive: boolean
  basePrice: number | null
  factorA: number | null
  factorB: number | null
  factorC: number | null
  effectiveFrom: string | null
}

type History = {
  rules: {
    id: string
    basePrice: number
    factorA: number
    factorB: number
    factorC: number
    effectiveFrom: string
  }[]
  changes: {
    id: string
    action: string
    oldValue: string | null
    newValue: string | null
    createdAt: string
    email: string
  }[]
}

const actionNames: Record<string, string> = {
  CategoryCreated: 'Kategori skapad',
  CategoryDeactivated: 'Kategori inaktiverad',
  BasePriceChanged: 'Grundpris ändrat',
}

async function request<T>(
  token: string,
  path = '',
  body?: object,
): Promise<T> {
  const response = await fetch(`/api/categories${path}`, {
    method: body === undefined ? 'GET' : 'POST',
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (!response.ok) {
    const data = await response.json().catch(() => null)

    throw new Error(
      data?.message || `Ändringen kunde inte genomföras (${response.status}).`,
    )
  }

  return response.json() as Promise<T>
}

function date(value: string) {
  return new Date(value).toLocaleString('sv-SE', {
    timeZone: 'Europe/Stockholm',
  })
}

export default function Categories({ token }: { token: string }) {
  const [categories, setCategories] = useState<Category[]>([])
  const [selectedId, setSelectedId] = useState('')
  const [name, setName] = useState('')
  const [basePrice, setBasePrice] = useState('')
  const [newPrice, setNewPrice] = useState('')
  const [history, setHistory] = useState<History | null>(null)
  const [editing, setEditing] = useState(false)
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  const selected = categories.find(item => item.id === selectedId)

  useEffect(() => {
    let active = true

    request<Category[]>(token)
      .then(rows => {
        if (active) setCategories(rows)
      })
      .catch(e => {
        if (active) setError(e.message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => { active = false }
  }, [token])

  async function perform(
    path: string, body: object, success: string,
  ) {
    setBusy(true)
    setError('')
    setMessage('')

    try {
      await request(token, path, body)
      setMessage(success)
      setEditing(false)
      setName('')
      setBasePrice('')
      setHistory(null)

      setCategories(await request<Category[]>(token))
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  async function showHistory(id: string) {
    setBusy(true)
    setError('')
    setSelectedId(id)
    setEditing(false)
    setHistory(null)

    try {
      setHistory(await request<History>(token, `/${id}/history`))
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="garment-layout">
      <section className="panel">
        <h2>Centrala prisregler</h2>

        <p>Grundpriserna gäller för samtliga butiker.
          Ändringar påverkar endast nya registreringar.</p>

        <div className="statistics-kpis">
          <div className="garment-form">
            <strong>A – Som nytt</strong>
            <span>100 % av grundpriset</span>
          </div>

          <div className="garment-form">
            <strong>B – Lite använt</strong>
            <span>70 % av grundpriset</span>
          </div>

          <div className="garment-form">
            <strong>C – Synligt använt</strong>
            <span>40 % av grundpriset</span>
          </div>
        </div>
      </section>

      <section className="panel">
        <h2>Kategorier</h2>

        {error && <p className="error" role="alert">{error}</p>}
        {message && <p className="garment-success" role="status">{message}</p>}
        {loading && <p>Laddar kategorier...</p>}

        <div className="garment-table-scroll">
          <table>
            <thead>
              <tr>
                <th>Kategori</th>
                <th>Grundpris</th>
                <th>Skick A</th>
                <th>Skick B</th>
                <th>Skick C</th>
                <th>Status</th>
                <th>Åtgärder</th>
              </tr>
            </thead>
            <tbody>
              {categories.map(category => (
                <tr key={category.id}>
                  <td>{category.name}</td>
                  <td>{category.basePrice ?? '—'} kr</td>
                  <td>{Math.round((category.basePrice ?? 0) *
                    (category.factorA ?? 1))} kr</td>
                  <td>{Math.round((category.basePrice ?? 0) *
                    (category.factorB ?? 0.7))} kr</td>
                  <td>{Math.round((category.basePrice ?? 0) *
                    (category.factorC ?? 0.4))} kr</td>
                  <td>{category.isActive ? 'Aktiv' : 'Inaktiv'}</td>
                  <td>
                    <div className="garment-button-row">
                      {category.isActive && (
                        <button disabled={busy} onClick={() => {
                          setSelectedId(category.id)
                          setNewPrice(String(category.basePrice ?? ''))
                          setEditing(true)
                          setHistory(null)
                          setError('')
                        }}>
                          Ändra grundpris
                        </button>
                      )}

                      <button className="garment-secondary"
                        disabled={busy}
                        onClick={() => void showHistory(category.id)}>
                        Historik
                      </button>

                      {category.isActive && (
                        <button className="garment-danger"
                          disabled={busy}
                          onClick={() => {
                            if (window.confirm(
                              `Inaktivera ${category.name}?`,
                            )) {
                              void perform(
                                `/${category.id}/deactivate`, {},
                                'Kategorin har inaktiverats.',
                              )
                            }
                          }}>
                          Inaktivera
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {editing && selected && (
        <section className="panel">
          <form className="garment-form" onSubmit={event => {
            event.preventDefault()

            void perform(
              `/${selected.id}/price`,
              { basePrice: Number(newPrice) },
              'Den nya prisregeln har sparats.',
            )
          }}>
            <h2>Ändra grundpris – {selected.name}</h2>

            <p>Nuvarande grundpris: {selected.basePrice} kr</p>

            <label>
              Nytt grundpris i kronor
              <input type="number" min={1} max={9999999999}
                step={1} required value={newPrice}
                onChange={event => setNewPrice(event.target.value)} />
            </label>

            <p>Tidigare registrerade plagg behåller sina priser.</p>

            <div className="garment-button-row">
              <button disabled={busy}>Spara ny prisregel</button>
              <button type="button" className="garment-secondary"
                onClick={() => setEditing(false)}>Avbryt</button>
            </div>
          </form>
        </section>
      )}

      {history && selected && (
        <section className="panel garment-history">
          <div className="garment-detail-heading">
            <h2>Historik – {selected.name}</h2>
            <button className="garment-secondary"
              onClick={() => setHistory(null)}>Stäng</button>
          </div>

          <h3>Tidigare och aktuella prisregler</h3>

          <div className="garment-table-scroll">
            <table>
              <thead>
                <tr>
                  <th>Grundpris</th>
                  <th>Gäller från</th>
                </tr>
              </thead>
              <tbody>
                {history.rules.map(rule => (
                  <tr key={rule.id}>
                    <td>{rule.basePrice} kr</td>
                    <td>{date(rule.effectiveFrom)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <h3>Ändringslogg</h3>

          {history.changes.length === 0 && (
            <p>Inga manuella ändringar registrerade.</p>
          )}

          {history.changes.map(change => (
            <article key={change.id}>
              <strong>{actionNames[change.action] || change.action}</strong>
              <p>{date(change.createdAt)} · {change.email}</p>
              <details>
                <summary>Visa tidigare och nya värden</summary>
                <p>Tidigare: {change.oldValue || '—'}</p>
                <p>Nytt: {change.newValue || '—'}</p>
              </details>
            </article>
          ))}
        </section>
      )}

      <section className="panel">
        <form className="garment-form" onSubmit={event => {
          event.preventDefault()

          void perform('', { name, basePrice: Number(basePrice) },
            'Kategorin har skapats.')
        }}>
          <h2>Skapa ny kategori</h2>

          <label>
            Kategorinamn
            <input maxLength={100} required value={name}
              onChange={event => setName(event.target.value)} />
          </label>

          <label>
            Grundpris i kronor
            <input type="number" min={1} max={9999999999}
              step={1} required value={basePrice}
              onChange={event => setBasePrice(event.target.value)} />
          </label>

          <button disabled={busy || !name.trim()}>
            Skapa kategori
          </button>
        </form>
      </section>
    </div>
  )
}
