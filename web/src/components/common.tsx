import type { ReactNode } from 'react'
import { ApiError } from '../api/client'
import type { OrderStatus, PagedResult } from '../api/types'
import { statusLabel } from '../format'

export function StatusBadge({ status }: { status: OrderStatus }) {
  return <span className={`badge status-${status}`}>{statusLabel(status)}</span>
}

export function OpenBadge({ isOpen }: { isOpen: boolean }) {
  return <span className={`badge ${isOpen ? 'open' : 'closed'}`}>{isOpen ? 'Open' : 'Closed'}</span>
}

export function VegMark() {
  return (
    <span className="veg" title="Vegetarian" aria-label="Vegetarian">
      ●
    </span>
  )
}

const reasonText = {
  NotFound: 'does not exist',
  DifferentRestaurant: 'is from another restaurant',
  Unavailable: 'is not available right now',
} as const

/** Shows an API error the way the API describes it: title, detail, field errors and problem dishes. */
export function ErrorPanel({ error }: { error: unknown }) {
  if (!error) return null
  if (!(error instanceof ApiError)) {
    return <div className="error">{error instanceof Error ? error.message : 'Something went wrong.'}</div>
  }
  const { problem, status } = error
  const fieldErrors = Object.entries(problem.errors ?? {})
  return (
    <div className="error" role="alert">
      <strong>
        {status ? `${status} · ` : ''}
        {problem.title ?? 'Request failed'}
      </strong>
      {problem.detail && <p>{problem.detail}</p>}
      {fieldErrors.length > 0 && (
        <ul>
          {fieldErrors.flatMap(([field, messages]) =>
            messages.map(message => (
              <li key={field + message}>
                <code>{field}</code>: {message}
              </li>
            )),
          )}
        </ul>
      )}
      {problem.problemDishes && (
        <ul>
          {problem.problemDishes.map(dish => (
            <li key={dish.dishId}>
              {dish.dishName ?? 'A dish'} {reasonText[dish.reason]}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

export function Loading({ loading, children }: { loading: boolean; children?: ReactNode }) {
  return loading ? <p className="muted">Loading…</p> : <>{children}</>
}

export function Pager<T>({ result, onPage }: { result: PagedResult<T> | undefined; onPage: (page: number) => void }) {
  if (!result || result.totalPages <= 1) return null
  return (
    <div className="pager">
      <button disabled={result.page <= 1} onClick={() => onPage(result.page - 1)}>
        ← Previous
      </button>
      <span>
        Page {result.page} of {result.totalPages} · {result.totalCount} in all
      </span>
      <button disabled={result.page >= result.totalPages} onClick={() => onPage(result.page + 1)}>
        Next →
      </button>
    </div>
  )
}

export function Empty({ children }: { children: ReactNode }) {
  return <p className="empty">{children}</p>
}
