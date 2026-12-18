import { useEffect, useState } from 'react'
import './Statistics.css'

type StoreStatistics = {
  storeId: string
  storeName: string
  isActive: boolean
  registeredCount: number
  soldCount: number
  recycledCount: number
  availableCount: number
  unsoldCount: number
  soldPercentage: number | null
  averageDaysOnHanger: number | null
  eligibleFor30DayTarget: number
  soldWithin30Days: number
  targetPercentage: number | null
  targetReached: boolean | null
}

const numberFormat = new Intl.NumberFormat('sv-SE', {
  maximumFractionDigits: 1,
})

function format(value: number | null, unit = '') {
  return value === null
    ? '—'
    : `${numberFormat.format(value)}${unit}`
}

export default function Statistics({ token }: { token: string }) {
  const [stores, setStores] = useState<StoreStatistics[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true

    fetch('/api/statistics', {
      headers: { Authorization: `Bearer ${token}` },
    })
      .then(async response => {
        if (!response.ok) {
          throw new Error('Statistiken kunde inte hämtas.')
        }

        return response.json() as Promise<StoreStatistics[]>
      })
      .then(data => {
        if (active) setStores(data)
      })
      .catch(e => {
        if (active) setError(e.message)
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => { active = false }
  }, [token])

  const totalRegistered = stores.reduce(
    (total, store) => total + store.registeredCount, 0,
  )

  const totalSold = stores.reduce(
    (total, store) => total + store.soldCount, 0,
  )

  const totalRecycled = stores.reduce(
    (total, store) => total + store.recycledCount, 0,
  )

  if (loading) return <p>Laddar statistik...</p>
  if (error) return <p className="error" role="alert">{error}</p>

  return (
    <div className="statistics-layout">
      <div className="statistics-kpis">
        <article className="panel statistics-kpi">
          <span>Totalt inlämnade plagg</span>
          <strong>{totalRegistered}</strong>
        </article>

        <article className="panel statistics-kpi">
          <span>Sålda plagg</span>
          <strong>{totalSold}</strong>
        </article>

        <article className="panel statistics-kpi">
          <span>Försäljningsandel</span>
          <strong>
            {format(totalRegistered > 0
              ? totalSold / totalRegistered * 100
              : null, ' %')}
          </strong>
        </article>

        <article className="panel statistics-kpi">
          <span>Återvunna plagg</span>
          <strong>{totalRecycled}</strong>
        </article>
      </div>

      <section className="panel">
        <h2>Statistik per butik</h2>

        {stores.length === 0 && <p>Inga butiker finns registrerade.</p>}

        <div className="garment-table-scroll">
          <table>
            <thead>
              <tr>
                <th>Butik</th>
                <th>Inlämnade</th>
                <th>Sålda</th>
                <th>Andel sålda</th>
                <th>Osålda</th>
                <th>Återvunna</th>
                <th>Genomsnittlig tid</th>
              </tr>
            </thead>
            <tbody>
              {stores.map(store => (
                <tr key={store.storeId}>
                  <td>
                    {store.storeName}
                    {!store.isActive && ' (Inaktiv)'}
                  </td>
                  <td>{store.registeredCount}</td>
                  <td>{store.soldCount}</td>
                  <td>{format(store.soldPercentage, ' %')}</td>
                  <td>{store.unsoldCount}</td>
                  <td>{store.recycledCount}</td>
                  <td>{format(store.averageDaysOnHanger, ' dagar')}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <p className="statistics-note">
          Felregistrerade plagg ingår inte. Återvunna plagg räknas
          som osålda.
        </p>
      </section>

      <section className="panel">
        <h2>30-dagarsmålet</h2>
        <p>Målet är att minst 50 % av giltiga plagg ska säljas
          inom 30 dagar.</p>

        <div className="statistics-targets">
          {stores.map(store => (
            <article className="statistics-target" key={store.storeId}>
              <h3>{store.storeName}</h3>

              {store.targetPercentage === null ? (
                <p>Statistikunderlag saknas. Inga giltiga plagg
                  är minst 30 dagar gamla.</p>
              ) : (
                <>
                  <div className="statistics-target-heading">
                    <strong>{format(store.targetPercentage, ' %')}</strong>
                    <span className={store.targetReached
                      ? 'statistics-good'
                      : 'statistics-warning'}>
                      {store.targetReached
                        ? 'Målet uppnått'
                        : 'Under målet'}
                    </span>
                  </div>

                  <div className="statistics-progress">
                    <div className="statistics-progress-value"
                      style={{ width: `${store.targetPercentage}%` }} />
                    <div className="statistics-progress-goal"
                      title="Mål: 50 procent" />
                  </div>

                  <p>{store.soldWithin30Days} av {
                    store.eligibleFor30DayTarget
                  } plagg sålda inom 30 dagar.</p>
                  <p className="statistics-note">Mål: 50 %</p>
                </>
              )}
            </article>
          ))}
        </div>

        <p className="statistics-note">
          Endast giltiga plagg registrerade för minst 30 dagar
          sedan ingår i måluppföljningen.
        </p>
      </section>
    </div>
  )
}
