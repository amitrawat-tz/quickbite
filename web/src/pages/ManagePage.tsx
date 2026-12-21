import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { dishes, nextStatus, orders, restaurants } from '../api/quickbite'
import { dishCategories, orderStatuses, type Dish, type DishCategory, type DishInput, type OrderStatus, type SortDirection } from '../api/types'
import { Empty, ErrorPanel, Loading, OpenBadge, Pager, StatusBadge, VegMark } from '../components/common'
import { categoryLabel, money, statusLabel, when } from '../format'
import { useApi } from '../hooks/useApi'
import { useSession } from '../state/session'

// The restaurant manager's screen: open/close (US-04), the menu (US-05 to US-07, US-15)
// and incoming orders, moved forward one step at a time (US-13).
export default function ManagePage() {
  const { session } = useSession()
  const restaurantId = session?.role === 'manager' ? session.restaurant.id : ''
  const details = useApi(() => restaurants.get(restaurantId), restaurantId)
  const [tab, setTab] = useState<'orders' | 'menu'>('orders')
  const [error, setError] = useState<unknown>()

  const toggleOpen = async () => {
    if (!details.data) return
    setError(undefined)
    try {
      await restaurants.setOpen(restaurantId, !details.data.isOpen)
      details.reload()
    } catch (reason) {
      setError(reason)
    }
  }

  return (
    <>
      <ErrorPanel error={details.error} />
      {details.data && (
        <div className="page-head">
          <div>
            <h1>{details.data.name}</h1>
            <p className="muted">
              {details.data.city} · {details.data.availableDishCount} dishes on sale · joined {when(details.data.joinedAt)}
            </p>
          </div>
          <div className="actions">
            <OpenBadge isOpen={details.data.isOpen} />
            <button onClick={toggleOpen}>{details.data.isOpen ? 'Close for orders' : 'Open for orders'}</button>
          </div>
        </div>
      )}
      <ErrorPanel error={error} />
      <div className="tabs">
        <button className={tab === 'orders' ? 'active' : ''} onClick={() => setTab('orders')}>
          Incoming orders
        </button>
        <button className={tab === 'menu' ? 'active' : ''} onClick={() => setTab('menu')}>
          Menu
        </button>
      </div>
      {tab === 'orders' ? <IncomingOrders restaurantId={restaurantId} /> : <MenuEditor restaurantId={restaurantId} onChanged={details.reload} />}
    </>
  )
}

function IncomingOrders({ restaurantId }: { restaurantId: string }) {
  const [status, setStatus] = useState<OrderStatus | undefined>('Placed')
  const [sortDirection, setSortDirection] = useState<SortDirection>('asc')
  const [page, setPage] = useState(1)
  const [error, setError] = useState<unknown>()
  const list = useApi(
    () => restaurants.orders(restaurantId, { status, sortDirection, page, pageSize: 10 }),
    [restaurantId, status, sortDirection, page],
  )

  const advance = async (orderId: string, next: OrderStatus) => {
    setError(undefined)
    try {
      await orders.setStatus(orderId, next)
      list.reload()
    } catch (reason) {
      setError(reason)
      list.reload()
    }
  }

  return (
    <>
      <div className="filters">
        <select
          value={status ?? ''}
          onChange={e => {
            setStatus((e.target.value || undefined) as OrderStatus | undefined)
            setPage(1)
          }}
        >
          <option value="">All statuses</option>
          {orderStatuses.map(s => (
            <option key={s} value={s}>
              {statusLabel(s)}
            </option>
          ))}
        </select>
        <select value={sortDirection} onChange={e => setSortDirection(e.target.value as SortDirection)}>
          <option value="asc">Oldest first (kitchen queue)</option>
          <option value="desc">Newest first</option>
        </select>
        <button onClick={list.reload}>Refresh</button>
      </div>
      <ErrorPanel error={error ?? list.error} />
      <Loading loading={list.loading && !list.data}>
        {list.data?.items.length === 0 && <Empty>No orders with this status.</Empty>}
        {!!list.data?.items.length && (
          <table className="table">
            <thead>
              <tr>
                <th>Placed</th>
                <th>Customer</th>
                <th>Dishes</th>
                <th className="num">Total</th>
                <th>Status</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {list.data.items.map(o => {
                const next = nextStatus(o.status)
                return (
                  <tr key={o.id}>
                    <td>
                      <Link to={`/orders/${o.id}`}>{when(o.placedAt)}</Link>
                    </td>
                    <td>{o.customerName}</td>
                    <td>{o.dishCount}</td>
                    <td className="num">{money(o.total)}</td>
                    <td>
                      <StatusBadge status={o.status} />
                    </td>
                    <td className="num">
                      {next && (
                        <button className="primary small" onClick={() => advance(o.id, next)}>
                          → {statusLabel(next)}
                        </button>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        )}
        <Pager result={list.data} onPage={setPage} />
      </Loading>
    </>
  )
}

const emptyDish: DishInput = { name: '', description: '', price: 0, category: 'MainCourse', isVegetarian: false }

function MenuEditor({ restaurantId, onChanged }: { restaurantId: string; onChanged: () => void }) {
  const [page, setPage] = useState(1)
  const menu = useApi(() => dishes.browse(restaurantId, { sortBy: 'name', page, pageSize: 20 }), [restaurantId, page])
  const [editing, setEditing] = useState<Dish | 'new' | null>(null)
  const [error, setError] = useState<unknown>()

  const refresh = () => {
    menu.reload()
    onChanged()
  }

  const toggleAvailable = async (dish: Dish) => {
    setError(undefined)
    try {
      await dishes.setAvailable(restaurantId, dish.id, !dish.isAvailable)
      refresh()
    } catch (reason) {
      setError(reason)
    }
  }

  return (
    <>
      <div className="filters">
        <button className="primary" onClick={() => setEditing('new')}>
          + Add a dish
        </button>
      </div>
      {editing && (
        <DishForm
          restaurantId={restaurantId}
          dish={editing === 'new' ? null : editing}
          onDone={saved => {
            setEditing(null)
            if (saved) refresh()
          }}
        />
      )}
      <ErrorPanel error={error ?? menu.error} />
      <Loading loading={menu.loading && !menu.data}>
        {menu.data?.items.length === 0 && <Empty>No dishes yet. Add the first one.</Empty>}
        {!!menu.data?.items.length && (
          <table className="table">
            <thead>
              <tr>
                <th>Dish</th>
                <th>Category</th>
                <th className="num">Price</th>
                <th>On sale</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {menu.data.items.map(dish => (
                <tr key={dish.id} className={dish.isAvailable ? '' : 'unavailable'}>
                  <td>
                    {dish.isVegetarian && <VegMark />} {dish.name}
                    {dish.description && <div className="muted small">{dish.description}</div>}
                  </td>
                  <td>{categoryLabel(dish.category)}</td>
                  <td className="num">{money(dish.price)}</td>
                  <td>
                    <label className="check">
                      <input type="checkbox" checked={dish.isAvailable} onChange={() => toggleAvailable(dish)} />
                      {dish.isAvailable ? 'Yes' : 'Sold out'}
                    </label>
                  </td>
                  <td className="num">
                    <button className="link" onClick={() => setEditing(dish)}>
                      Edit
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        <Pager result={menu.data} onPage={setPage} />
      </Loading>
    </>
  )
}

function DishForm({ restaurantId, dish, onDone }: { restaurantId: string; dish: Dish | null; onDone: (saved: boolean) => void }) {
  const [form, setForm] = useState<DishInput>(() =>
    dish
      ? { name: dish.name, description: dish.description, price: dish.price, category: dish.category, isVegetarian: dish.isVegetarian }
      : emptyDish,
  )
  const [price, setPrice] = useState(dish ? String(dish.price) : '')
  const [error, setError] = useState<unknown>()

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setError(undefined)
    const body: DishInput = { ...form, description: form.description?.trim() || null, price: Number(price) }
    try {
      if (dish) await dishes.update(restaurantId, dish.id, body)
      else await dishes.add(restaurantId, body)
      onDone(true)
    } catch (reason) {
      setError(reason)
    }
  }

  return (
    <form className="card stack" onSubmit={submit}>
      <h3>{dish ? `Edit ${dish.name} (US-06)` : 'Add a dish (US-05)'}</h3>
      <div className="form-grid">
        <label>
          Name
          <input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} required maxLength={100} />
        </label>
        <label>
          Price (₹)
          <input type="number" min="0.01" max="10000" step="0.01" value={price} onChange={e => setPrice(e.target.value)} required />
        </label>
        <label>
          Category
          <select value={form.category} onChange={e => setForm({ ...form, category: e.target.value as DishCategory })}>
            {dishCategories.map(c => (
              <option key={c} value={c}>
                {categoryLabel(c)}
              </option>
            ))}
          </select>
        </label>
        <label className="check">
          <input type="checkbox" checked={form.isVegetarian} onChange={e => setForm({ ...form, isVegetarian: e.target.checked })} />
          Vegetarian (US-15)
        </label>
      </div>
      <label>
        Description (optional)
        <textarea value={form.description ?? ''} onChange={e => setForm({ ...form, description: e.target.value })} maxLength={500} rows={2} />
      </label>
      {dish && <p className="muted small">A new price applies to new orders only: past orders keep the price they were placed at.</p>}
      <ErrorPanel error={error} />
      <div className="actions">
        <button type="button" className="link" onClick={() => onDone(false)}>
          Cancel
        </button>
        <button className="primary">{dish ? 'Save changes' : 'Add dish'}</button>
      </div>
    </form>
  )
}
