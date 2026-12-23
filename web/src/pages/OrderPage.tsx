import { useState, type FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { nextStatus, orders } from '../api/quickbite'
import type { OrderStatus } from '../api/types'
import { ErrorPanel, Loading, StatusBadge } from '../components/common'
import { money, statusLabel, when } from '../format'
import { useApi } from '../hooks/useApi'
import { useSession } from '../state/session'

const steps: OrderStatus[] = ['Placed', 'Preparing', 'OutForDelivery', 'Delivered']

// US-11 view an order, US-13 move it forward (manager), US-14/US-16 cancel it with a reason (customer).
export default function OrderPage() {
  const { orderId = '' } = useParams()
  const location = useLocation()
  const justPlaced = (location.state as { justPlaced?: boolean } | null)?.justPlaced
  const { session } = useSession()
  const order = useApi(() => orders.get(orderId), orderId)
  const [actionError, setActionError] = useState<unknown>()
  const [reason, setReason] = useState('')
  const [cancelling, setCancelling] = useState(false)

  const run = async (action: () => Promise<unknown>) => {
    setActionError(undefined)
    try {
      await action()
      setCancelling(false)
      order.reload()
    } catch (reasonForFailure) {
      setActionError(reasonForFailure)
    }
  }

  const cancel = (event: FormEvent) => {
    event.preventDefault()
    void run(() => orders.cancel(orderId, reason))
  }

  const o = order.data
  const isCustomer = session?.role === 'customer'
  const isManager = session?.role === 'manager' && session.restaurant.id === o?.restaurantId
  const next = o ? nextStatus(o.status) : null

  return (
    <>
      <Link to={isManager ? '/manage' : '/orders'} className="back">
        ← {isManager ? 'Incoming orders' : 'My orders'}
      </Link>
      <ErrorPanel error={order.error} />
      <Loading loading={order.loading && !o}>
        {o && (
          <>
            {justPlaced && o.status === 'Placed' && <div className="notice success">Order placed. {o.restaurantName} has it now.</div>}
            <div className="page-head">
              <div>
                <h1>Order from {o.restaurantName}</h1>
                <p className="muted">
                  For {o.customerName} · placed {when(o.placedAt)} · last change {when(o.statusChangedAt)}
                </p>
              </div>
              <StatusBadge status={o.status} />
            </div>

            {o.status === 'Cancelled' ? (
              <div className="notice">
                Cancelled{o.cancelledAt ? ` on ${when(o.cancelledAt)}` : ''}.{' '}
                {o.cancellationReason ? <>Reason: “{o.cancellationReason}”</> : 'No reason was recorded (cancelled before Sprint 2).'}
              </div>
            ) : (
              <ol className="progress">
                {steps.map((step, index) => (
                  <li key={step} className={index <= steps.indexOf(o.status) ? 'done' : ''}>
                    {statusLabel(step)}
                  </li>
                ))}
              </ol>
            )}

            <table className="table">
              <thead>
                <tr>
                  <th>Dish</th>
                  <th>Price when ordered</th>
                  <th>Quantity</th>
                  <th className="num">Line total</th>
                </tr>
              </thead>
              <tbody>
                {o.lines.map(line => (
                  <tr key={line.dishId}>
                    <td>{line.dishName}</td>
                    <td>{money(line.unitPrice)}</td>
                    <td>{line.quantity}</td>
                    <td className="num">{money(line.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
              <tfoot>
                <tr>
                  <td colSpan={3}>Subtotal</td>
                  <td className="num">{money(o.subtotal)}</td>
                </tr>
                <tr>
                  <td colSpan={3}>Delivery fee</td>
                  <td className="num">{o.deliveryFee === 0 ? 'Free' : money(o.deliveryFee)}</td>
                </tr>
                <tr className="total">
                  <td colSpan={3}>Total</td>
                  <td className="num">{money(o.total)}</td>
                </tr>
              </tfoot>
            </table>

            <ErrorPanel error={actionError} />
            <div className="actions">
              {isManager && next && (
                <button className="primary" onClick={() => run(() => orders.setStatus(orderId, next))}>
                  Move to “{statusLabel(next)}”
                </button>
              )}
              {isCustomer && o.status === 'Placed' && !cancelling && (
                <button onClick={() => setCancelling(true)}>Cancel order</button>
              )}
              {isCustomer && o.status !== 'Placed' && o.status !== 'Cancelled' && (
                <p className="muted small">The restaurant has started on this order, so it can't be cancelled any more.</p>
              )}
            </div>
            {cancelling && (
              <form className="card stack" onSubmit={cancel}>
                <label>
                  Why are you cancelling? (US-16)
                  <textarea value={reason} onChange={e => setReason(e.target.value)} maxLength={250} rows={2} placeholder="e.g. Ordered by mistake" />
                </label>
                <div className="actions">
                  <button type="button" className="link" onClick={() => setCancelling(false)}>
                    Keep the order
                  </button>
                  <button className="danger">Cancel order</button>
                </div>
              </form>
            )}
          </>
        )}
      </Loading>
    </>
  )
}
