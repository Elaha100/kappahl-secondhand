import { useEffect, useRef, useState } from 'react'
import './Garments.css'

export type GarmentStatus = 'Available' | 'Sold' | 'Recycled' | 'Invalid'

export type Garment = {
  id: string
  garmentNumber: string
  intakeNumber: string
  storeId: string
  storeName: string
  brand: string
  categoryId: string
  category: string
  size: string
  condition: string
  originalSuggestedPrice: number
  currentPrice: number
  registeredAt: string
  soldAt: string | null
  recycledAt: string | null
  status: GarmentStatus
}

type AuditEntry = {
  id: string
  action: string
  oldValue: string | null
  newValue: string | null
  reason: string | null
  createdAt: string
  email: string
}

type Category = {
  id: string
  name: string
}

type CatalogCategory = {
  id?: string
  categoryId?: string
  name?: string
  category?: string
}

const statusNames: Record<GarmentStatus, string> = {
  Available: 'Tillgänglig',
  Sold: 'Såld',
  Recycled: 'Återvunnen',
  Invalid: 'Felregistrerad',
}

const actionNames: Record<string, string> = {
  Registered: 'Registrerat plagg',
  Corrected: 'Rättad information',
  PriceAdjusted: 'Justerat pris',
  Sold: 'Markerat som sålt',
  SaleUndone: 'Ångrad försäljning',
  Invalidated: 'Markerat som felregistrerat',
  Recycled: 'Markerat som återvunnet',
}

async function request<T>(
  token: string,
  path: string,
  options?: RequestInit,
): Promise<T> {
  const headers = new Headers(options?.headers)
  headers.set('Authorization', `Bearer ${token}`)

  if (options?.body) {
    headers.set('Content-Type', 'application/json')
  }

  const response = await fetch(`/api/${path}`, { ...options, headers })

  if (!response.ok) {
    const body: { message?: string; error?: string } | null =
      await response.json().catch(() => null)

    throw new Error(
      body?.message || body?.error ||
        (response.status === 403
          ? 'Du saknar behörighet.'
          : `Begäran misslyckades (${response.status}).`),
    )
  }

  return response.json() as Promise<T>
}

function date(value: string) {
  return new Date(value).toLocaleString('sv-SE', {
    timeZone: 'Europe/Stockholm',
  })
}

function sameDay(value: string) {
  const formatter = new Intl.DateTimeFormat('sv-SE', {
    timeZone: 'Europe/Stockholm',
  })

  return formatter.format(new Date(value)) === formatter.format(new Date())
}

function formatSnapshot(value: string | null) {
  if (!value) return '—'

  try {
    return JSON.stringify(JSON.parse(value), null, 2)
  } catch {
    return value
  }
}

function GarmentActions({
  token,
  garment,
  coordinator,
  onUpdated,
}: {
  token: string
  garment: Garment
  coordinator: boolean
  onUpdated: () => Promise<void>
}) {
  const [mode, setMode] = useState<'price' | 'correct' | 'invalid' | null>(null)
  const [price, setPrice] = useState(String(garment.currentPrice))
  const [reason, setReason] = useState('')
  const [categoryId, setCategoryId] = useState(garment.categoryId)
  const [size, setSize] = useState(garment.size)
  const [condition, setCondition] = useState(garment.condition)
  const [categories, setCategories] = useState<Category[]>([])
  const [history, setHistory] = useState<AuditEntry[] | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  const minPrice = Math.ceil(garment.originalSuggestedPrice * 0.8)
  const maxPrice = Math.floor(garment.originalSuggestedPrice * 1.2)

  const sizes = garment.brand === 'Newbie'
    ? Array.from({ length: 17 }, (_, index) => String(44 + index * 6))
    : ['XS', 'S', 'M', 'L', 'XL', 'XXL']

  async function loadHistory() {
    try {
      setHistory(await request<AuditEntry[]>(
        token, `garments/${garment.id}/history`,
      ))
    } catch (e) {
      setError((e as Error).message)
    }
  }

  async function beginCorrection() {
    setError('')
    setMessage('')
    setBusy(true)

    try {
      const catalog = await request<
        CatalogCategory[] | { categories: CatalogCategory[] }
      >(token, 'intakes/catalog')

      const rows = Array.isArray(catalog) ? catalog : catalog.categories

      const options = new Map<string, string>([
        [garment.categoryId, garment.category],
      ])

      for (const item of rows) {
        const id = item.id || item.categoryId
        const name = item.name || item.category

        if (id && name) options.set(id, name)
      }

      setCategories(Array.from(options, ([id, name]) => ({ id, name })))
      setCategoryId(garment.categoryId)
      setSize(garment.size)
      setCondition(garment.condition)
      setMode('correct')
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  async function perform(action: string, body: object, success: string) {
    setBusy(true)
    setError('')
    setMessage('')

    try {
      await request(token, `garments/${garment.id}/${action}`, {
        method: 'POST',
        body: JSON.stringify(body),
      })

      setMode(null)
      setReason('')
      setMessage(success)

      try {
        await onUpdated()
        if (history !== null) await loadHistory()
      } catch {
        setError('Ändringen sparades, men vyn kunde inte uppdateras.')
      }
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="garment-actions">
      {!coordinator && garment.status === 'Available' && (
        <div className="garment-button-row">
          <button disabled={busy} onClick={() => void beginCorrection()}>
            Rätta information
          </button>

          <button disabled={busy} onClick={() => {
            setPrice(String(garment.currentPrice))
            setReason('')
            setError('')
            setMode('price')
          }}>
            Justera pris
          </button>

          <button disabled={busy} onClick={() => {
            if (window.confirm(`Markera ${garment.garmentNumber} som sålt?`)) {
              void perform('sell', {}, 'Plagget har markerats som sålt.')
            }
          }}>
            Markera som sålt
          </button>

          <button className="garment-danger" disabled={busy} onClick={() => {
            setReason('')
            setError('')
            setMode('invalid')
          }}>
            Felregistrerat plagg
          </button>
        </div>
      )}

      {!coordinator && garment.status === 'Sold' && (
        garment.soldAt && sameDay(garment.soldAt) ? (
          <button disabled={busy} onClick={() => {
            if (window.confirm('Ångra försäljningen?')) {
              void perform('undo-sale', {}, 'Försäljningen har ångrats.')
            }
          }}>
            Ångra försäljning
          </button>
        ) : (
          <p>Försäljningen kan inte ångras efter försäljningsdagen.</p>
        )
      )}

      {mode === 'price' && garment.status === 'Available' && (
        <form className="garment-form" onSubmit={(event) => {
          event.preventDefault()
          void perform('price', {
            price: Number(price), reason,
          }, 'Priset har uppdaterats.')
        }}>
          <h3>Justera pris</h3>

          <p>Ursprungligt prisförslag: {garment.originalSuggestedPrice} kr</p>
          <p>Aktuellt pris: {garment.currentPrice} kr</p>
          <p>Tillåtet pris: {minPrice}–{maxPrice} kr</p>

          <label>
            Nytt pris
            <input type="number" min={minPrice} max={maxPrice}
              step={1} required value={price}
              onChange={event => setPrice(event.target.value)} />
          </label>

          <label>
            Motivering
            <textarea required value={reason}
              onChange={event => setReason(event.target.value)} />
          </label>

          <div className="garment-button-row">
            <button disabled={busy || !reason.trim()}>Spara pris</button>
            <button type="button" className="garment-secondary"
              onClick={() => setMode(null)} disabled={busy}>Avbryt</button>
          </div>
        </form>
      )}

      {mode === 'correct' && garment.status === 'Available' && (
        <form className="garment-form" onSubmit={(event) => {
          event.preventDefault()
          void perform('correct', { categoryId, size, condition },
            'Plaggets information har uppdaterats.')
        }}>
          <h3>Rätta information</h3>

          <label>
            Kategori
            <select value={categoryId}
              onChange={event => setCategoryId(event.target.value)}>
              {categories.map(category => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
          </label>

          <label>
            Storlek
            <select value={size}
              onChange={event => setSize(event.target.value)}>
              {sizes.map(item => (
                <option key={item} value={item}>{item}</option>
              ))}
            </select>
          </label>

          <label>
            Skick
            <select value={condition}
              onChange={event => setCondition(event.target.value)}>
              <option value="A">A – Som nytt</option>
              <option value="B">B – Lite använt</option>
              <option value="C">C – Synligt använt</option>
            </select>
          </label>

          <p>Vid ändrad kategori eller skick räknas priset om med
            de historiska prisreglerna.</p>

          <div className="garment-button-row">
            <button disabled={busy}>Spara rättning</button>
            <button type="button" className="garment-secondary"
              onClick={() => setMode(null)} disabled={busy}>Avbryt</button>
          </div>
        </form>
      )}

      {mode === 'invalid' && garment.status === 'Available' && (
        <form className="garment-form" onSubmit={(event) => {
          event.preventDefault()

          if (window.confirm('Bekräfta felregistreringen?')) {
            void perform('invalidate', { reason },
              'Plagget har markerats som felregistrerat.')
          }
        }}>
          <h3>Markera som felregistrerat</h3>
          <p>Plaggets uppgifter och historik bevaras.</p>

          <label>
            Motivering
            <textarea required value={reason}
              onChange={event => setReason(event.target.value)} />
          </label>

          <div className="garment-button-row">
            <button className="garment-danger"
              disabled={busy || !reason.trim()}>Bekräfta</button>
            <button type="button" className="garment-secondary"
              onClick={() => setMode(null)} disabled={busy}>Avbryt</button>
          </div>
        </form>
      )}

      {error && <p className="error" role="alert">{error}</p>}
      {message && <p className="garment-success" role="status">{message}</p>}

      <button className="garment-secondary"
        onClick={() => history === null
          ? void loadHistory()
          : setHistory(null)}>
        {history === null ? 'Visa ändringshistorik' : 'Dölj ändringshistorik'}
      </button>

      {history !== null && (
        <section className="garment-history">
          <h3>Ändringshistorik</h3>

          {history.length === 0 && <p>Inga registrerade ändringar.</p>}

          {history.map(item => (
            <article key={item.id}>
              <strong>{actionNames[item.action] || item.action}</strong>
              <p>{date(item.createdAt)} · {item.email}</p>
              {item.reason && <p>Motivering: {item.reason}</p>}

              <details>
                <summary>Visa tidigare och nya värden</summary>
                <p>Tidigare värde</p>
                <pre>{formatSnapshot(item.oldValue)}</pre>
                <p>Nytt värde</p>
                <pre>{formatSnapshot(item.newValue)}</pre>
              </details>
            </article>
          ))}
        </section>
      )}
    </div>
  )
}

export default function Garments({
  token,
  coordinator,
}: {
  token: string
  coordinator: boolean
}) {
  const [garments, setGarments] = useState<Garment[]>([])
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [store, setStore] = useState('')
  const [selected, setSelected] = useState<Garment | null>(null)
  const [loading, setLoading] = useState(true)
  const [detailLoading, setDetailLoading] = useState(false)
  const [error, setError] = useState('')
  const detailRef = useRef<HTMLElement>(null)

  useEffect(() => {
    let active = true

    request<Garment[]>(token, 'garments')
      .then(items => { if (active) setGarments(items) })
      .catch(e => { if (active) setError(e.message) })
      .finally(() => { if (active) setLoading(false) })

    return () => { active = false }
  }, [token])

  const selectedId = selected?.id

  useEffect(() => {
    if (selectedId) {
      detailRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' })
    }
  }, [selectedId])

  const stores = [...new Map(
    garments.map(item => [item.storeId, item.storeName]),
  )]

  const filtered = garments.filter(item => {
    const text = [
      item.garmentNumber, item.intakeNumber,
      item.brand, item.category, item.size,
    ].join(' ').toLowerCase()

    return text.includes(search.trim().toLowerCase()) &&
      (!status || item.status === status) &&
      (!store || item.storeId === store)
  })

  async function open(id: string) {
    setDetailLoading(true)
    setError('')

    try {
      setSelected(await request<Garment>(token, `garments/${id}`))
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setDetailLoading(false)
    }
  }

  async function refresh(id: string) {
    const updated = await request<Garment>(token, `garments/${id}`)
    setGarments(items => items.map(item =>
      item.id === id ? updated : item,
    ))
    setSelected(current => current?.id === id ? updated : current)
  }

  return (
    <div className="garment-layout">
      <section className="panel">
        <div className="filters">
          <label>
            Sök plagg
            <input value={search}
              placeholder="Plaggnummer, märke, storlek..."
              onChange={event => setSearch(event.target.value)} />
          </label>

          <label>
            Status
            <select value={status}
              onChange={event => setStatus(event.target.value)}>
              <option value="">Alla statusar</option>
              {Object.entries(statusNames).map(([key, name]) => (
                <option key={key} value={key}>{name}</option>
              ))}
            </select>
          </label>

          {coordinator && (
            <label>
              Butik
              <select value={store}
                onChange={event => setStore(event.target.value)}>
                <option value="">Alla butiker</option>
                {stores.map(([id, name]) => (
                  <option key={id} value={id}>{name}</option>
                ))}
              </select>
            </label>
          )}
        </div>

        {error && <p className="error" role="alert">{error}</p>}

        <p>{loading ? 'Laddar plagg...' : `${filtered.length} plagg`}</p>

        <div className="garment-table-scroll">
          <table>
            <thead>
              <tr>
                <th>Plaggnummer</th>
                {coordinator && <th>Butik</th>}
                <th>Varumärke</th>
                <th>Kategori</th>
                <th>Storlek</th>
                <th>Skick</th>
                <th>Pris</th>
                <th>Status</th>
                <th>Detaljer</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map(item => (
                <tr key={item.id}>
                  <td>
                    <button className="garment-number"
                      disabled={detailLoading}
                      onClick={() => void open(item.id)}>
                      {item.garmentNumber}
                    </button>
                  </td>
                  {coordinator && <td>{item.storeName}</td>}
                  <td>{item.brand}</td>
                  <td>{item.category}</td>
                  <td>{item.size}</td>
                  <td>{item.condition}</td>
                  <td>{item.currentPrice} kr</td>
                  <td>{statusNames[item.status]}</td>
                  <td>
                    <button disabled={detailLoading}
                      onClick={() => void open(item.id)}>Visa</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {selected && (
        <section className="panel" ref={detailRef}>
          <div className="garment-detail-heading">
            <h2>{selected.garmentNumber}</h2>
            <button className="garment-secondary"
              onClick={() => setSelected(null)}>Stäng</button>
          </div>

          <dl className="garment-details">
            <div><dt>Inlämning</dt><dd>{selected.intakeNumber}</dd></div>
            <div><dt>Butik</dt><dd>{selected.storeName}</dd></div>
            <div><dt>Varumärke</dt><dd>{selected.brand}</dd></div>
            <div><dt>Kategori</dt><dd>{selected.category}</dd></div>
            <div><dt>Storlek</dt><dd>{selected.size}</dd></div>
            <div><dt>Skick</dt><dd>{selected.condition}</dd></div>
            <div><dt>Prisförslag</dt>
              <dd>{selected.originalSuggestedPrice} kr</dd></div>
            <div><dt>Aktuellt pris</dt><dd>{selected.currentPrice} kr</dd></div>
            <div><dt>Status</dt><dd>{statusNames[selected.status]}</dd></div>
            <div><dt>Registrerat</dt><dd>{date(selected.registeredAt)}</dd></div>
            {selected.soldAt && (
              <div><dt>Sålt</dt><dd>{date(selected.soldAt)}</dd></div>
            )}
            {selected.recycledAt && (
              <div><dt>Återvunnet</dt><dd>{date(selected.recycledAt)}</dd></div>
            )}
          </dl>

          <GarmentActions key={selected.id} token={token}
            garment={selected} coordinator={coordinator}
            onUpdated={() => refresh(selected.id)} />
        </section>
      )}
    </div>
  )
}
