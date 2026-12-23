import { useState } from 'react'
import { Link } from 'react-router-dom'
import { restaurants, type RestaurantFilter } from '../api/quickbite'
import { Empty, ErrorPanel, Loading, OpenBadge, Pager } from '../components/common'
import { Icon } from '../components/Icon'
import { day } from '../format'
import { useApi } from '../hooks/useApi'

// US-02: browse restaurants by city and open status, sorted and paged.
export default function RestaurantsPage() {
  const [filter, setFilter] = useState<RestaurantFilter>({ isOpen: true, sortBy: 'name', sortDirection: 'asc', page: 1, pageSize: 9 })
  const [city, setCity] = useState('')
  const list = useApi(() => restaurants.browse(filter), filter)

  const change = (next: Partial<RestaurantFilter>) => setFilter(current => ({ ...current, ...next, page: next.page ?? 1 }))

  return (
    <>
      <h1>Restaurants</h1>
      <div className="filters">
        <form
          onSubmit={e => {
            e.preventDefault()
            change({ city: city.trim() || undefined })
          }}
        >
          <input aria-label="City" placeholder="City, e.g. Pune" value={city} onChange={e => setCity(e.target.value)} />
          <button>Search</button>
        </form>
        <label className="check">
          <input type="checkbox" checked={filter.isOpen === true} onChange={e => change({ isOpen: e.target.checked || undefined })} />
          Open now
        </label>
        <select
          aria-label="Sort by"
          value={`${filter.sortBy}:${filter.sortDirection}`}
          onChange={e => {
            const [sortBy, sortDirection] = e.target.value.split(':') as [RestaurantFilter['sortBy'], RestaurantFilter['sortDirection']]
            change({ sortBy, sortDirection })
          }}
        >
          <option value="name:asc">Name A–Z</option>
          <option value="name:desc">Name Z–A</option>
          <option value="joinedAt:desc">Newest first</option>
          <option value="joinedAt:asc">Oldest first</option>
        </select>
      </div>

      <ErrorPanel error={list.error} />
      <Loading loading={list.loading} hasData={!!list.data}>
        {list.data?.items.length === 0 && <Empty>No restaurants match. Try another city, or clear "Open now".</Empty>}
        <div className="grid wide-tiles">
          {list.data?.items.map(r => (
            <Link key={r.id} to={`/restaurants/${r.id}`} className="tile">
              <div className="tile-head">
                <h2>{r.name}</h2>
                <OpenBadge isOpen={r.isOpen} />
              </div>
              <p className="place">
                <Icon name="pin" size={18} /> {r.city}
              </p>
              <p className="hint">On QuickBite since {day(r.joinedAt)}</p>
            </Link>
          ))}
        </div>
        <Pager result={list.data} onPage={page => change({ page })} />
      </Loading>
    </>
  )
}
