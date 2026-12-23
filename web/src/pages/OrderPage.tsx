import { useState, type FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { nextStatus, orders } from '../api/quickbite'
import type { OrderStatus } from '../api/types'
import { ErrorPanel, Loading, StatusBadge } from '../components/common'
import { Icon } from '../components/Icon'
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
  const [busy, setBusy] = useState(false)

  const run = async (action: () => Promise<unknown>) => {
    setActionError(undefined)
    setBusy(true)
    try {
      await action()
      setCancelling(false)
      order.reload()
    } catch (reasonForFailure) {
      setActionError(reasonForFailure)
    } finally {
      setBusy(false)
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
    <div className="order">
      <Link to={isManager ? '/manage' : '/orders'} className="back">
        <Icon name="back" size={18} /> {isManager ? 'Incoming orders' : 'My orders'}
      </Link>
      <ErrorPanel error={order.error} />
      <Loading loading={order.loading} hasData={!!o}>
        {o && (
          <>
            {justPlaced && o.status === 'Placed' && <div className="notice" role="status">Order placed. {o.restaurantName} has it now.</div>}
            <div className="page-head">
              <div>
                <h1>Order from {o.restaurantName}</h1>
                <p>
                  For {o.customerName} · placed {when(o.placedAt)} · last change {when(o.statusChangedAt)}
                </p>
              </div>
              <StatusBadge status={o.status} />
            </div>

            {o.status === 'Cancelled' ? (
              <div className="notice">
                Cancelled{o.cancelledAt ? ` on ${when(o.cancelledAt)}` : ''}.{' '}
                {o.cancellationReason ? <>Reason: “{o.cancellationReason}”</> : 'No reason was recorded.'}
              </div>
            ) : (
              <ol className="progress" aria-label="Order progress">
                {steps.map((step, index) => (
                  <li
                    key={step}
                    className={index <= steps.indexOf(o.status) ? 'done' : ''}
                    aria-current={step === o.status ? 'step' : undefined}
                  >
                    <span className="dot">{index <= steps.indexOf(o.status) && <Icon name="check" size={16} />}</span>
                    {statusLabel(step)}
                  </li>
                ))}
              </ol>
            )}

            <table className="table receipt">
              <thead>
                <tr>
                  <th>Dish</th>
                  <th className="num">Price when ordered</th>
                  <th className="num">Quantity</th>
                  <th className="num">Line total</th>
                </tr>
              </thead>
              <tbody>
                {o.lines.map(line => (
                  <tr key={line.dishId}>
                    <td>{line.dishName}</td>
                    <td className="num" data-label="Price when ordered">{money(line.unitPrice)}</td>
                    <td className="num" data-label="Quantity">{line.quantity}</td>
                    <td className="num" data-label="Line total">{money(line.lineTotal)}</td>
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
                <button className="primary" disabled={busy} onClick={() => run(() => orders.setStatus(orderId, next))}>
                  Move to {statusLabel(next).toLowerCase()}
                </button>
              )}
              {isCustomer && o.status === 'Placed' && !cancelling && (
                <button onClick={() => setCancelling(true)}>Cancel order</button>
              )}
              {isCustomer && o.status !== 'Placed' && o.status !== 'Cancelled' && (
                <p className="hint">The restaurant has started on this order, so it can't be cancelled any more.</p>
              )}
            </div>
            {cancelling && (
              <form className="panel stack" onSubmit={cancel}>
                <label>
                  Why are you cancelling?
                  <textarea autoFocus value={reason} onChange={e => setReason(e.target.value)} maxLength={250} rows={2} placeholder="e.g. Ordered by mistake" />
                </label>
                <div className="actions">
                  <button type="button" className="link" onClick={() => setCancelling(false)}>
                    Keep the order
                  </button>
                  <button className="danger" disabled={busy}>Cancel order</button>
                </div>
              </form>
            )}
          </>
        )}
      </Loading>
    </div>
  )
}
