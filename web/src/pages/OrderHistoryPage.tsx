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
      <Loading loading={history.loading}>
        {history.data?.items.length === 0 && (
          <Empty>
            No orders here yet. <Link to="/restaurants">Order something →</Link>
          </Empty>
        )}
        {!!history.data?.items.length && (
          <table className="table clickable">
            <thead>
              <tr>
                <th>Placed</th>
                <th>Restaurant</th>
                <th>Dishes</th>
                <th className="num">Total</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {history.data.items.map(o => (
                <tr key={o.id}>
                  <td>
                    <Link to={`/orders/${o.id}`}>{when(o.placedAt)}</Link>
                  </td>
                  <td>{o.restaurantName}</td>
                  <td>{o.dishCount}</td>
                  <td className="num">{money(o.total)}</td>
                  <td>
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
