import { useEffect, useState } from 'react'
import { api } from './api'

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
  status: string
}

const statusNames: Record<string, string> = {
  Available: 'Tillgänglig',
  Sold: 'Såld',
  Recycled: 'Återvunnen',
  Invalid: 'Felregistrerad',
}

export default function Garments({
  token, coordinator,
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
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true

    api<Garment[]>(token, 'garments')
      .then(items => {
        if (active) setGarments(items)
      })
      .catch(err => {
        if (active) setError(err.message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => { active = false }
  }, [token])

  const filtered = garments.filter(item => {
    const matchesSearch = [
      item.garmentNumber, item.intakeNumber,
      item.brand, item.category, item.size,
    ].join(' ').toLowerCase().includes(search.toLowerCase())

    return matchesSearch
      && (!status || item.status === status)
      && (!store || item.storeId === store)
  })

  const stores = [...new Map(
    garments.map(item => [item.storeId, item.storeName]),
  )]

  async function openGarment(id: string) {
    setError('')

    try {
      setSelected(await api<Garment>(token, `garments/${id}`))
    } catch (err) {
      setError((err as Error).message)
    }
  }

  return (
    <section className="panel">
      {error && <p className="error" role="alert">{error}</p>}

      <div className="filters">
        <div>
          <label htmlFor="search">Sök plagg</label>
          <input id="search" value={search}
            onChange={event => setSearch(event.target.value)}
            placeholder="Plaggnummer, märke, storlek..." />
        </div>

        <div>
          <label htmlFor="status">Status</label>
          <select id="status" value={status}
            onChange={event => setStatus(event.target.value)}>
            <option value="">Alla statusar</option>
            {Object.entries(statusNames).map(([key, name]) =>
              <option key={key} value={key}>{name}</option>)}
          </select>
        </div>

        {coordinator && (
          <div>
            <label htmlFor="store">Butik</label>
            <select id="store" value={store}
              onChange={event => setStore(event.target.value)}>
              <option value="">Alla butiker</option>
              {stores.map(([id, name]) =>
                <option key={id} value={id}>{name}</option>)}
            </select>
          </div>
        )}
      </div>

      <p>{filtered.length} plagg</p>

      {loading ? <p>Hämtar plagg...</p> : (
        <div className="table-scroll">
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
                <th>Åtgärd</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map(item => (
                <tr key={item.id}>
                  <td>{item.garmentNumber}</td>
                  {coordinator && <td>{item.storeName}</td>}
                  <td>{item.brand}</td>
                  <td>{item.category}</td>
                  <td>{item.size}</td>
                  <td>{item.condition}</td>
                  <td>{item.currentPrice} kr</td>
                  <td>{statusNames[item.status]}</td>
                  <td>
                    <button className="secondary"
                      onClick={() => openGarment(item.id)}>
                      Visa
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {!filtered.length && <p>Inga plagg hittades.</p>}
        </div>
      )}

      {selected && (
        <section className="panel">
          <h2>{selected.garmentNumber}</h2>
          <p>Inlämning: {selected.intakeNumber}</p>
          <p>Butik: {selected.storeName}</p>
          <p>Varumärke: {selected.brand}</p>
          <p>Kategori: {selected.category}</p>
          <p>Storlek: {selected.size}</p>
          <p>Skick: {selected.condition}</p>
          <p>Ursprungligt prisförslag: {selected.originalSuggestedPrice} kr</p>
          <p>Aktuellt pris: {selected.currentPrice} kr</p>
          <p>Status: {statusNames[selected.status]}</p>
          <p>Registrerad: {new Date(selected.registeredAt).toLocaleDateString('sv-SE')}</p>
          <button onClick={() => setSelected(null)}>Stäng</button>
        </section>
      )}
    </section>
  )
}
