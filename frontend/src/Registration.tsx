import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { api } from './api'

type Category = {
  id: string
  name: string
  basePrice: number
  factorA: number
  factorB: number
  factorC: number
}

type Catalog = {
  brands: string[]
  adultSizes: string[]
  childSizes: string[]
  categories: Category[]
}

type Intake = {
  id: string
  intakeNumber: string
  count: number
}

type Garment = {
  garmentNumber: string
  currentPrice: number
}

export default function Registration({ token }: { token: string }) {
  const [catalog, setCatalog] = useState<Catalog | null>(null)
  const [intakes, setIntakes] = useState<Intake[]>([])
  const [intakeId, setIntakeId] = useState('')
  const [brand, setBrand] = useState('Kappahl')
  const [categoryId, setCategoryId] = useState('')
  const [size, setSize] = useState('')
  const [condition, setCondition] = useState('')
  const [saved, setSaved] = useState<Garment | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true

    Promise.all([
      api<Catalog>(token, 'intakes/catalog'),
      api<Intake[]>(token, 'intakes/today'),
    ]).then(([data, items]) => {
      if (active) {
        setCatalog(data)
        setIntakes(items)
      }
    }).catch(err => {
      if (active) setError(err.message)
    })

    return () => { active = false }
  }, [token])

  const category = catalog?.categories.find(c => c.id === categoryId)

  const factor = condition === 'A' ? category?.factorA
    : condition === 'B' ? category?.factorB
    : condition === 'C' ? category?.factorC : undefined

  const price = category && factor !== undefined
    ? Math.round(category.basePrice * factor)
    : null

  async function createIntake() {
    setBusy(true)
    setError('')

    try {
      const item = await api<Intake>(token, 'intakes', {
        method: 'POST',
      })
      setIntakes(previous => [item, ...previous])
      setIntakeId(item.id)
      setSaved(null)
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setBusy(false)
    }
  }

  async function register(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!intakeId || !categoryId || !size || !condition || busy) return

    setBusy(true)
    setError('')

    try {
      const item = await api<Garment>(
        token,
        `intakes/${intakeId}/garments`,
        {
          method: 'POST',
          body: JSON.stringify({ brand, categoryId, size, condition }),
        },
      )

      setSaved(item)
      setIntakes(previous => previous.map(i =>
        i.id === intakeId ? { ...i, count: i.count + 1 } : i,
      ))
      setCategoryId('')
      setSize('')
      setCondition('')
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel registration">
      {error && <p className="error" role="alert">{error}</p>}

      <h2>Inlämning</h2>

      <button onClick={createIntake} disabled={busy || !catalog}>
        Ny inlämning
      </button>

      <label htmlFor="intake">Fortsätt dagens inlämning</label>
      <select id="intake" value={intakeId}
        disabled={busy}
        onChange={event => {
          setIntakeId(event.target.value)
          setSaved(null)
        }}>
        <option value="">Välj inlämning</option>
        {intakes.map(item => (
          <option key={item.id} value={item.id}>
            {item.intakeNumber} ({item.count} plagg)
          </option>
        ))}
      </select>

      {saved && (
        <div className="success" role="status">
          <strong>Plagget har sparats!</strong>
          <p>Plaggnummer: {saved.garmentNumber}</p>
          <p>Pris: {saved.currentPrice} kr</p>
        </div>
      )}

      {intakeId && catalog && (
        <form onSubmit={register}>
          <h2>Registrera plagg</h2>

          <label htmlFor="brand">Varumärke</label>
          <select id="brand" value={brand} onChange={event => {
            setBrand(event.target.value)
            setSize('')
          }}>
            {catalog.brands.map(item => (
              <option key={item}>{item}</option>
            ))}
          </select>

          <label htmlFor="category">Kategori</label>
          <select id="category" required value={categoryId}
            onChange={event => setCategoryId(event.target.value)}>
            <option value="">Välj kategori</option>
            {catalog.categories.map(item => (
              <option key={item.id} value={item.id}>{item.name}</option>
            ))}
          </select>

          <label htmlFor="size">Storlek</label>
          <select id="size" required value={size}
            onChange={event => setSize(event.target.value)}>
            <option value="">Välj storlek</option>
            {(brand === 'Kappahl' ? catalog.adultSizes : catalog.childSizes)
              .map(item => <option key={item}>{item}</option>)}
          </select>

          <fieldset>
            <legend>Skick</legend>
            <div className="condition-options">
              {[
                ['A', 'Som nytt'],
                ['B', 'Lite använt'],
                ['C', 'Synligt använt'],
              ].map(([value, name]) => (
                <button key={value} type="button"
                  aria-pressed={condition === value}
                  className={condition === value ? 'selected' : 'secondary'}
                  onClick={() => setCondition(value)}>
                  {value} – {name}
                </button>
              ))}
            </div>
          </fieldset>

          <div className="price-box">
            Prisförslag
            <strong>{price === null ? '—' : `${price} kr`}</strong>
          </div>

          <button type="submit"
            disabled={busy || price === null || !size}>
            {busy ? 'Sparar...' : 'Spara och registrera nästa'}
          </button>
        </form>
      )}
    </section>
  )
}
