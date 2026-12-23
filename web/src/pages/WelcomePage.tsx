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
      <div className="welcome-head">
        <h1>Order food, or run the kitchen</h1>
        <p>Continue as a customer to place an order, or as a restaurant to prepare it.</p>
      </div>
      <div className="columns">
        <CustomerEntry />
        <ManagerEntry />
      </div>
    </>
  )
}

const sampleEmails = ['priya.sharma@example.com', 'rahul.verma@example.com', 'ananya.iyer@example.com']

function CustomerEntry() {
  const { signIn } = useSession()
  const navigate = useNavigate()
  const [mode, setMode] = useState<'login' | 'signup'>('login')
  const [email, setEmail] = useState(sampleEmails[0])
  const [fullName, setFullName] = useState('')
  const [phone, setPhone] = useState('')
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  const switchTo = (next: 'login' | 'signup') => {
    setMode(next)
    setError(undefined)
    if (next !== mode) setEmail(next === 'login' ? sampleEmails[0] : '')
  }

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
    <section className="panel">
      <h2>Customer</h2>
      <div className="segmented" role="group" aria-label="Customer account">
        <button type="button" aria-pressed={mode === 'login'} onClick={() => switchTo('login')}>
          I have an account
        </button>
        <button type="button" aria-pressed={mode === 'signup'} onClick={() => switchTo('signup')}>
          Sign up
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
        <button className="primary wide" disabled={busy}>
          {mode === 'login' ? 'Continue' : 'Create account'}
        </button>
        {mode === 'login' && (
          <div className="samples">
            <p className="hint">Sample customers</p>
            {sampleEmails.map(sample => (
              <button key={sample} type="button" aria-pressed={email === sample} onClick={() => setEmail(sample)}>
                {sample}
              </button>
            ))}
          </div>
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
    <section className="panel">
      <h2>Restaurant manager</h2>
      <ErrorPanel error={list.error} />
      <Loading loading={list.loading} hasData={!!list.data}>
        {list.data?.items.length === 0 && <Empty>No restaurants yet. Add yours below.</Empty>}
        <ul className="pick-list">
          {list.data?.items.map(r => (
            <li key={r.id}>
              <button className="row-button" onClick={() => manage(r)}>
                <span>
                  <strong>{r.name}</strong>
                  <span className="hint">{r.city}</span>
                </span>
                <OpenBadge isOpen={r.isOpen} />
              </button>
            </li>
          ))}
        </ul>
        <Pager result={list.data} onPage={setPage} />
      </Loading>

      <h3>Add a new restaurant</h3>
      <form onSubmit={onboard} className="inline-form">
        <input aria-label="Restaurant name" placeholder="Name" value={name} onChange={e => setName(e.target.value)} required maxLength={100} />
        <input aria-label="City" placeholder="City" value={city} onChange={e => setCity(e.target.value)} required maxLength={100} />
        <button>Add</button>
      </form>
      <ErrorPanel error={error} />
    </section>
  )
}
