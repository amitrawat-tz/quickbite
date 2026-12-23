import { useState } from 'react'
import { Link } from 'react-router-dom'
import { customers } from '../api/quickbite'
import { orderStatuses, type OrderStatus } from '../api/types'
import { Empty, ErrorPanel, Loading, Pager, StatusBadge } from '../components/common'
import { money, statusLabel, when } from '../format'
import { useApi } from '../hooks/useApi'
import { useSession } from '../state/session'

// US-12: the customer's orders, newest first, optionally by status.
export default function OrderHistoryPage() {
  const { session } = useSession()
  const customerId = session?.role === 'customer' ? session.customer.id : ''
  const [status, setStatus] = useState<OrderStatus | undefined>()
  const [page, setPage] = useState(1)
  const history = useApi(() => customers.orders(customerId, { status, page, pageSize: 10 }), [customerId, status, page])

  return (
    <>
      <h1>My orders</h1>
      <div className="filters">
        <select
          aria-label="Status"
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
      </div>
      <ErrorPanel error={history.error} />
      <Loading loading={history.loading} hasData={!!history.data}>
        {history.data?.items.length === 0 && (
          <Empty>
            {status ? 'No orders with this status.' : 'No orders yet.'} <Link to="/restaurants">Find a restaurant</Link>
          </Empty>
        )}
        {!!history.data?.items.length && (
          <table className="table">
            <thead>
              <tr>
                <th>Placed</th>
                <th>Restaurant</th>
                <th className="num">Dishes</th>
                <th className="num">Total</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {history.data.items.map(o => (
                <tr key={o.id}>
                  <td>
                    <Link to={`/orders/${o.id}`} aria-label={`${when(o.placedAt)}, ${o.restaurantName}, ${money(o.total)}`}>{when(o.placedAt)}</Link>
                  </td>
                  <td data-label="Restaurant">{o.restaurantName}</td>
                  <td className="num" data-label="Dishes">{o.dishCount}</td>
                  <td className="num" data-label="Total">{money(o.total)}</td>
                  <td data-label="Status">
                    <StatusBadge status={o.status} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        <Pager result={history.data} onPage={setPage} />
      </Loading>
    </>
  )
}
