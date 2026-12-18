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

type RecycledToday = {
  id: string
  garmentNumber: string
  brand: string
  category: string
  size: string
  recycledAt: string
}

async function getRows<T>(token: string, path: string): Promise<T[]> {
  const response = await fetch(path, {
    headers: { Authorization: `Bearer ${token}` },
  })

  if (!response.ok) {
    throw new Error('Kunde inte hämta återvinningslistan.')
  }

  return response.json()
}

function getLists(token: string) {
  return Promise.all([
    getRows<RecyclingItem>(token, '/api/recycling'),
    getRows<RecycledToday>(token, '/api/recycling/today'),
  ])
}

export default function Recycling({ token }: { token: string }) {
  const [items, setItems] = useState<RecyclingItem[]>([])
  const [recent, setRecent] = useState<RecycledToday[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  useEffect(() => {
    let active = true

    void getLists(token)
      .then(([eligible, today]) => {
        if (active) {
          setItems(eligible)
          setRecent(today)
        }
      })
      .catch(e => {
        if (active) setError(e.message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => { active = false }
  }, [token])

  async function change(
    item: RecyclingItem | RecycledToday,
    undo: boolean,
  ) {
    const question = undo
      ? `Ångra återvinningen av ${item.garmentNumber}?`
      : `Bekräfta återvinning av ${item.garmentNumber}?`

    if (!window.confirm(question)) return

    setBusy(true)
    setError('')
    setMessage('')

    try {
      const action = undo ? 'undo-recycling' : 'recycle'

      const response = await fetch(
        `/api/garments/${item.id}/${action}`,
        {
          method: 'POST',
          headers: { Authorization: `Bearer ${token}` },
        },
      )

      if (!response.ok) {
        const body = await response.json().catch(() => null)
        throw new Error(
          body?.message || 'Åtgärden kunde inte genomföras.',
        )
      }

      setMessage(undo
        ? `${item.garmentNumber} är åter tillgängligt.`
        : `${item.garmentNumber} har markerats som återvunnet.`)

      const [eligible, today] = await getLists(token)
      setItems(eligible)
      setRecent(today)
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
                        onClick={() => void change(item, false)}>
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

      <hr />

      <h2>Återvunna idag</h2>

      <p>En felaktig återvinningsmarkering kan ångras samma kalenderdag.</p>

      {!loading && !error && recent.length === 0 && (
        <p>Inga plagg har markerats som återvunna idag.</p>
      )}

      {recent.length > 0 && (
        <div className="garment-table-scroll">
          <table>
            <thead>
              <tr>
                <th>Plaggnummer</th>
                <th>Varumärke</th>
                <th>Kategori</th>
                <th>Storlek</th>
                <th>Återvunnet kl.</th>
                <th>Åtgärd</th>
              </tr>
            </thead>
            <tbody>
              {recent.map(item => (
                <tr key={item.id}>
                  <td>{item.garmentNumber}</td>
                  <td>{item.brand}</td>
                  <td>{item.category}</td>
                  <td>{item.size}</td>
                  <td>
                    {new Date(item.recycledAt).toLocaleTimeString('sv-SE', {
                      timeZone: 'Europe/Stockholm',
                      hour: '2-digit',
                      minute: '2-digit',
                    })}
                  </td>
                  <td>
                    <button disabled={busy}
                      onClick={() => void change(item, true)}>
                      Ångra återvinning
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
