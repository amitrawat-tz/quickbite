import type { ReactNode } from 'react'
import { ApiError } from '../api/client'
import type { OrderStatus, PagedResult } from '../api/types'
import { statusLabel } from '../format'
import { Icon } from './Icon'

export function StatusBadge({ status }: { status: OrderStatus }) {
  return <span className={`badge status-${status}`}>{statusLabel(status)}</span>
}

export function OpenBadge({ isOpen }: { isOpen: boolean }) {
  return <span className={`badge ${isOpen ? 'open' : 'closed'}`}>{isOpen ? 'Open' : 'Closed'}</span>
}

/** The mark Indian menus use: a green dot for vegetarian, a brown triangle for not. */
export function VegMark({ vegetarian }: { vegetarian: boolean }) {
  const label = vegetarian ? 'Vegetarian' : 'Not vegetarian'
  return <span className={vegetarian ? 'veg' : 'veg non-veg'} role="img" title={label} aria-label={label} />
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
    return (
      <div className="error" role="alert">
        <Icon name="alert" />
        <div>{error instanceof Error ? error.message : 'Something went wrong. Try again.'}</div>
      </div>
    )
  }
  const { problem, status } = error
  const fieldErrors = Object.entries(problem.errors ?? {})
  return (
    <div className="error" role="alert">
      <Icon name="alert" />
      <div>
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
    </div>
  )
}

/** Placeholder blocks on the first load. After that the old content stays, dimmed, until the new answer arrives. */
export function Loading({ loading, hasData, children }: { loading: boolean; hasData: boolean; children?: ReactNode }) {
  if (loading && !hasData) {
    return (
      <div className="skeleton" role="status" aria-label="Loading">
        <span />
        <span />
        <span />
      </div>
    )
  }
  return (
    <div className="loaded" aria-busy={loading}>
      {children}
    </div>
  )
}

export function Pager<T>({ result, onPage }: { result: PagedResult<T> | undefined; onPage: (page: number) => void }) {
  if (!result || result.totalPages <= 1) return null
  return (
    <nav className="pager" aria-label="Pages">
      <button disabled={result.page <= 1} onClick={() => onPage(result.page - 1)}>
        <Icon name="back" size={18} /> Previous
      </button>
      <span>
        Page {result.page} of {result.totalPages} · {result.totalCount} in all
      </span>
      <button disabled={result.page >= result.totalPages} onClick={() => onPage(result.page + 1)}>
        Next <Icon name="next" size={18} />
      </button>
    </nav>
  )
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="empty">{children}</div>
}
