import { useEffect, useState } from 'react'

type RecyclingItem = {
  id: string
  garmentNumber: string
  brand: string
  category: string
  size: string
  condition: string
  currentPrice: number
  registeredAt: string
  daysOnHanger: number
}

export default function Recycling({ token }: { token: string }) {
  const [items, setItems] = useState<RecyclingItem[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  useEffect(() => {
    let active = true

    fetch('/api/recycling', {
      headers: { Authorization: `Bearer ${token}` },
    })
      .then(async response => {
        if (!response.ok) {
          throw new Error('Kunde inte hämta återvinningslistan.')
        }

        return response.json() as Promise<RecyclingItem[]>
      })
      .then(rows => {
        if (active) setItems(rows)
      })
      .catch(e => {
        if (active) setError(e.message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => { active = false }
  }, [token])

  async function recycle(item: RecyclingItem) {
    if (!window.confirm(
      `Bekräfta återvinning av ${item.garmentNumber}?`,
    )) return

    setBusy(true)
    setError('')
    setMessage('')

    try {
      const response = await fetch(
        `/api/garments/${item.id}/recycle`,
        {
          method: 'POST',
          headers: { Authorization: `Bearer ${token}` },
        },
      )

      if (!response.ok) {
        const body = await response.json().catch(() => null)

        throw new Error(
          body?.message || 'Återvinningen kunde inte genomföras.',
        )
      }

      setItems(current => current.filter(row => row.id !== item.id))
      setMessage(`${item.garmentNumber} har markerats som återvunnet.`)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <h2>Plagg för återvinning</h2>

      <p>Osålda plagg som har varit tillgängliga i minst 60 dagar.
        Bekräfta återvinningen när plagget har tagits bort från butiken.</p>

      {loading && <p>Laddar plagg...</p>}
      {error && <p className="error" role="alert">{error}</p>}
      {message && <p className="garment-success" role="status">{message}</p>}

      {!loading && !error && items.length === 0 && (
        <p>Det finns inga plagg som behöver återvinnas just nu.</p>
      )}

      {items.length > 0 && (
        <>
          <p><strong>{items.length} plagg redo för återvinning</strong></p>

          <div className="garment-table-scroll">
            <table>
              <thead>
                <tr>
                  <th>Plaggnummer</th>
                  <th>Varumärke</th>
                  <th>Kategori</th>
                  <th>Storlek</th>
                  <th>Pris</th>
                  <th>Antal dagar</th>
                  <th>Åtgärd</th>
                </tr>
              </thead>
              <tbody>
                {items.map(item => (
                  <tr key={item.id}>
                    <td>{item.garmentNumber}</td>
                    <td>{item.brand}</td>
                    <td>{item.category}</td>
                    <td>{item.size}</td>
                    <td>{item.currentPrice} kr</td>
                    <td>{item.daysOnHanger}</td>
                    <td>
                      <button disabled={busy}
                        onClick={() => void recycle(item)}>
                        Bekräfta återvinning
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  )
}
