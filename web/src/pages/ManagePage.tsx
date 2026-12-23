import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { dishes, nextStatus, orders, restaurants } from '../api/quickbite'
import { dishCategories, orderStatuses, type Dish, type DishCategory, type DishInput, type OrderStatus, type SortDirection } from '../api/types'
import { Empty, ErrorPanel, Loading, OpenBadge, Pager, StatusBadge, VegMark } from '../components/common'
import { Icon } from '../components/Icon'
import { categoryLabel, day, money, statusLabel, when } from '../format'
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
            <p>
              {details.data.city} · {details.data.availableDishCount} dishes on sale · joined {day(details.data.joinedAt)}
            </p>
          </div>
          <div className="actions">
            <OpenBadge isOpen={details.data.isOpen} />
            <button onClick={toggleOpen}>{details.data.isOpen ? 'Close for orders' : 'Open for orders'}</button>
          </div>
        </div>
      )}
      <ErrorPanel error={error} />
      <div className="segmented" role="group" aria-label="Section">
        <button aria-pressed={tab === 'orders'} onClick={() => setTab('orders')}>
          Incoming orders
        </button>
        <button aria-pressed={tab === 'menu'} onClick={() => setTab('menu')}>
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
  const [moving, setMoving] = useState<string | null>(null)
  const [moved, setMoved] = useState<{ customerName: string; status: OrderStatus } | null>(null)
  const list = useApi(
    () => restaurants.orders(restaurantId, { status, sortDirection, page, pageSize: 10 }),
    [restaurantId, status, sortDirection, page],
  )

  const advance = async (orderId: string, customerName: string, next: OrderStatus) => {
    setError(undefined)
    setMoving(orderId)
    try {
      await orders.setStatus(orderId, next)
      setMoved({ customerName, status: next })
    } catch (reason) {
      setMoved(null)
      setError(reason)
    } finally {
      setMoving(null)
      list.reload()
    }
  }

  const show = (next: OrderStatus | undefined) => {
    setStatus(next)
    setPage(1)
    setMoved(null)
  }

  return (
    <>
      <div className="filters">
        <select
          aria-label="Status"
          value={status ?? ''}
          onChange={e => show((e.target.value || undefined) as OrderStatus | undefined)}
        >
          <option value="">All statuses</option>
          {orderStatuses.map(s => (
            <option key={s} value={s}>
              {statusLabel(s)}
            </option>
          ))}
        </select>
        <select aria-label="Sort by" value={sortDirection} onChange={e => setSortDirection(e.target.value as SortDirection)}>
          <option value="asc">Oldest first</option>
          <option value="desc">Newest first</option>
        </select>
        <button onClick={list.reload}>
          <Icon name="refresh" size={18} /> Refresh
        </button>
      </div>
      <ErrorPanel error={error ?? list.error} />
      {moved && (
        <div className="notice with-action" role="status">
          <span>
            {moved.customerName}'s order is now {statusLabel(moved.status).toLowerCase()}.
          </span>
          {status && <button onClick={() => show(moved.status)}>Show {statusLabel(moved.status).toLowerCase()} orders</button>}
        </div>
      )}
      <Loading loading={list.loading} hasData={!!list.data}>
        {list.data?.items.length === 0 && <Empty>No orders with this status.</Empty>}
        {!!list.data?.items.length && (
          <table className="table">
            <thead>
              <tr>
                <th>Placed</th>
                <th>Customer</th>
                <th className="num">Dishes</th>
                <th className="num">Total</th>
                <th>Status</th>
                <th className="num">Next step</th>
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
                    <td data-label="Customer">{o.customerName}</td>
                    <td className="num" data-label="Dishes">{o.dishCount}</td>
                    <td className="num" data-label="Total">{money(o.total)}</td>
                    <td data-label="Status">
                      <StatusBadge status={o.status} />
                    </td>
                    <td className="num">
                      {next && (
                        <button
                          className="primary"
                          disabled={moving === o.id}
                          aria-label={`Move to ${statusLabel(next).toLowerCase()}: ${o.customerName}, ${when(o.placedAt)}`}
                          onClick={() => advance(o.id, o.customerName, next)}
                        >
                          Move to {statusLabel(next).toLowerCase()}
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
          <Icon name="plus" size={18} /> Add a dish
        </button>
      </div>
      <div className={editing ? 'with-form' : ''}>
        {editing && (
          <DishForm
            // A new form for each dish, so one dish's values are never saved over another's.
            key={editing === 'new' ? 'new' : editing.id}
            restaurantId={restaurantId}
            dish={editing === 'new' ? null : editing}
            onDone={saved => {
              setEditing(null)
              if (saved) refresh()
            }}
          />
        )}
        <div>
          <ErrorPanel error={error ?? menu.error} />
          <Loading loading={menu.loading} hasData={!!menu.data}>
            {menu.data?.items.length === 0 && <Empty>No dishes yet. Add the first one.</Empty>}
            {!!menu.data?.items.length && (
              <table className="table">
                <thead>
                  <tr>
                    <th>Dish</th>
                    <th>Category</th>
                    <th className="num">Price</th>
                    <th>On sale</th>
                    <th>
                      <span className="visually-hidden">Edit</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {menu.data.items.map(dish => (
                    <tr key={dish.id} className={dish.isAvailable ? '' : 'unavailable'}>
                      <td>
                        <VegMark vegetarian={dish.isVegetarian} />
                        {dish.name}
                        {dish.description && <div className="hint">{dish.description}</div>}
                      </td>
                      <td data-label="Category">{categoryLabel(dish.category)}</td>
                      <td className="num" data-label="Price">{money(dish.price)}</td>
                      <td data-label="On sale">
                        <label className="check">
                          <input type="checkbox" aria-label={`${dish.name} on sale`} checked={dish.isAvailable} onChange={() => toggleAvailable(dish)} />
                          {dish.isAvailable ? 'Yes' : 'Sold out'}
                        </label>
                      </td>
                      <td className="num">
                        <button className="link" onClick={() => setEditing(dish)} aria-label={`Edit ${dish.name}`}>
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
        </div>
      </div>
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
    <form className="panel stack" onSubmit={submit}>
      <h2>{dish ? `Edit ${dish.name}` : 'Add a dish'}</h2>
      <div className="form-grid">
        <label>
          Name
          <input autoFocus value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} required maxLength={100} />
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
          Vegetarian
        </label>
      </div>
      <label>
        Description (optional)
        <textarea value={form.description ?? ''} onChange={e => setForm({ ...form, description: e.target.value })} maxLength={500} rows={2} />
      </label>
      {dish && <p className="hint">A new price applies to new orders only: past orders keep the price they were placed at.</p>}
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
