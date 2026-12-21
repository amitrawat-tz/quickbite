import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { customers, restaurants } from '../api/quickbite'
import type { Restaurant } from '../api/types'
import { Empty, ErrorPanel, Loading, OpenBadge, Pager } from '../components/common'
import { useApi } from '../hooks/useApi'
import { useSession } from '../state/session'

// The API has no log-in, so this page only records who is using the app.
export default function WelcomePage() {
  const { session } = useSession()
  if (session?.role === 'customer') return <Navigate to="/restaurants" replace />
  if (session?.role === 'manager') return <Navigate to="/manage" replace />

  return (
    <>
      <section className="hero">
        <h1>QuickBite</h1>
        <p>Order food from local restaurants, or run your restaurant's menu and kitchen queue.</p>
      </section>
      <div className="columns">
        <CustomerEntry />
        <ManagerEntry />
      </div>
    </>
  )
}

function CustomerEntry() {
  const { signIn } = useSession()
  const navigate = useNavigate()
  const [mode, setMode] = useState<'login' | 'signup'>('login')
  const [email, setEmail] = useState('priya.sharma@example.com')
  const [fullName, setFullName] = useState('')
  const [phone, setPhone] = useState('')
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    try {
      const customer =
        mode === 'login' ? await customers.findByEmail(email.trim()) : await customers.signUp(fullName, email, phone)
      if (!customer) {
        setError(new Error(`No customer has the email ${email.trim()}. Sign up instead.`))
        return
      }
      signIn({ role: 'customer', customer })
      navigate('/restaurants')
    } catch (reason) {
      setError(reason)
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card">
      <h2>I'm hungry</h2>
      <div className="tabs">
        <button className={mode === 'login' ? 'active' : ''} onClick={() => setMode('login')}>
          I have an account
        </button>
        <button className={mode === 'signup' ? 'active' : ''} onClick={() => setMode('signup')}>
          Sign up (US-09)
        </button>
      </div>
      <form onSubmit={submit} className="stack">
        {mode === 'signup' && (
          <label>
            Full name
            <input value={fullName} onChange={e => setFullName(e.target.value)} required maxLength={100} />
          </label>
        )}
        <label>
          Email
          <input type="email" value={email} onChange={e => setEmail(e.target.value)} required />
        </label>
        {mode === 'signup' && (
          <label>
            Phone (10 digits)
            <input value={phone} onChange={e => setPhone(e.target.value)} required inputMode="numeric" />
          </label>
        )}
        <ErrorPanel error={error} />
        <button className="primary" disabled={busy}>
          {mode === 'login' ? 'Continue' : 'Create account'}
        </button>
        {mode === 'login' && (
          <p className="muted small">
            Sample customers: priya.sharma@example.com, rahul.verma@example.com, ananya.iyer@example.com
          </p>
        )}
      </form>
    </section>
  )
}

function ManagerEntry() {
  const { signIn } = useSession()
  const navigate = useNavigate()
  const [page, setPage] = useState(1)
  const [name, setName] = useState('')
  const [city, setCity] = useState('')
  const [error, setError] = useState<unknown>()
  const list = useApi(() => restaurants.browse({ page, pageSize: 6, sortBy: 'name' }), page)

  const manage = (restaurant: Restaurant) => {
    signIn({ role: 'manager', restaurant: { id: restaurant.id, name: restaurant.name, city: restaurant.city } })
    navigate('/manage')
  }

  const onboard = async (event: FormEvent) => {
    event.preventDefault()
    setError(undefined)
    try {
      manage(await restaurants.create(name, city))
    } catch (reason) {
      setError(reason)
    }
  }

  return (
    <section className="card">
      <h2>I run a restaurant</h2>
      <ErrorPanel error={list.error} />
      <Loading loading={list.loading}>
        {list.data?.items.length === 0 && <Empty>No restaurants yet. Onboard yours below.</Empty>}
        <ul className="pick-list">
          {list.data?.items.map(r => (
            <li key={r.id}>
              <button className="row-button" onClick={() => manage(r)}>
                <span>
                  <strong>{r.name}</strong> <span className="muted">{r.city}</span>
                </span>
                <OpenBadge isOpen={r.isOpen} />
              </button>
            </li>
          ))}
        </ul>
        <Pager result={list.data} onPage={setPage} />
      </Loading>

      <h3>Onboard a new restaurant (US-01)</h3>
      <form onSubmit={onboard} className="inline-form">
        <input placeholder="Name" value={name} onChange={e => setName(e.target.value)} required maxLength={100} />
        <input placeholder="City" value={city} onChange={e => setCity(e.target.value)} required maxLength={100} />
        <button className="primary">Onboard</button>
      </form>
      <ErrorPanel error={error} />
    </section>
  )
}
