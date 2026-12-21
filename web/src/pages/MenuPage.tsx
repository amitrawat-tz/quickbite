import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { dishes, restaurants, type MenuFilter } from '../api/quickbite'
import { dishCategories, type Dish, type DishCategory } from '../api/types'
import { Empty, ErrorPanel, Loading, OpenBadge, Pager, VegMark } from '../components/common'
import { categoryLabel, money } from '../format'
import { useApi } from '../hooks/useApi'
import { useCart } from '../state/cart'

// US-03 (restaurant details) and US-08/US-15 (browse its menu), with "add to cart".
export default function MenuPage() {
  const { restaurantId = '' } = useParams()
  const restaurant = useApi(() => restaurants.get(restaurantId), restaurantId)
  const [filter, setFilter] = useState<MenuFilter>({ availableOnly: true, sortBy: 'name', sortDirection: 'asc', page: 1, pageSize: 12 })
  const [maxPrice, setMaxPrice] = useState('')
  const menu = useApi(() => dishes.browse(restaurantId, filter), [restaurantId, filter])
  const { add, cart, itemCount } = useCart()
  const [notice, setNotice] = useState<string | null>(null)

  const change = (next: Partial<MenuFilter>) => setFilter(current => ({ ...current, ...next, page: next.page ?? 1 }))

  const addToCart = (dish: Dish) => {
    const problem = add(dish, restaurant.data?.name ?? '')
    setNotice(problem ?? `Added ${dish.name}.`)
  }

  if (restaurant.error) return <ErrorPanel error={restaurant.error} />
  const details = restaurant.data
  const cartHere = cart?.restaurantId === restaurantId

  return (
    <>
      <Link to="/restaurants" className="back">
        ← Restaurants
      </Link>
      {details && (
        <div className="page-head">
          <div>
            <h1>{details.name}</h1>
            <p className="muted">
              {details.city} · {details.availableDishCount} dishes available
            </p>
          </div>
          <OpenBadge isOpen={details.isOpen} />
        </div>
      )}
      {details && !details.isOpen && <div className="notice">This restaurant is closed, so it isn't taking orders right now.</div>}

      <div className="filters">
        <select value={filter.category ?? ''} onChange={e => change({ category: (e.target.value || undefined) as DishCategory | undefined })}>
          <option value="">All categories</option>
          {dishCategories.map(c => (
            <option key={c} value={c}>
              {categoryLabel(c)}
            </option>
          ))}
        </select>
        <form
          onSubmit={e => {
            e.preventDefault()
            change({ maxPrice: maxPrice ? Number(maxPrice) : undefined })
          }}
        >
          <input type="number" min="1" step="1" placeholder="Max price ₹" value={maxPrice} onChange={e => setMaxPrice(e.target.value)} />
          <button>Apply</button>
        </form>
        <label className="check">
          <input type="checkbox" checked={filter.availableOnly === true} onChange={e => change({ availableOnly: e.target.checked || undefined })} />
          Available only
        </label>
        <label className="check">
          <input type="checkbox" checked={filter.vegetarianOnly === true} onChange={e => change({ vegetarianOnly: e.target.checked || undefined })} />
          Vegetarian
        </label>
        <select
          value={`${filter.sortBy}:${filter.sortDirection}`}
          onChange={e => {
            const [sortBy, sortDirection] = e.target.value.split(':') as [MenuFilter['sortBy'], MenuFilter['sortDirection']]
            change({ sortBy, sortDirection })
          }}
        >
          <option value="name:asc">Name A–Z</option>
          <option value="price:asc">Price: low to high</option>
          <option value="price:desc">Price: high to low</option>
        </select>
      </div>

      <ErrorPanel error={menu.error} />
      <Loading loading={menu.loading}>
        {menu.data?.items.length === 0 && <Empty>No dishes match these filters.</Empty>}
        <div className="grid">
          {menu.data?.items.map(dish => (
            <div key={dish.id} className={`card dish ${dish.isAvailable ? '' : 'unavailable'}`}>
              <div className="tile-head">
                <h3>
                  {dish.isVegetarian && <VegMark />} {dish.name}
                </h3>
                <strong>{money(dish.price)}</strong>
              </div>
              <p className="muted small">{categoryLabel(dish.category)}</p>
              {dish.description && <p>{dish.description}</p>}
              <button
                className="primary"
                disabled={!dish.isAvailable || !details?.isOpen}
                title={!dish.isAvailable ? 'Not available right now' : !details?.isOpen ? 'The restaurant is closed' : undefined}
                onClick={() => addToCart(dish)}
              >
                {dish.isAvailable ? 'Add to cart' : 'Sold out'}
              </button>
            </div>
          ))}
        </div>
        <Pager result={menu.data} onPage={page => change({ page })} />
      </Loading>
      {(notice || (cartHere && itemCount > 0)) && (
        // Fixed to the bottom of the window, so adding a dish never moves the dishes under the pointer.
        <div className="cart-bar" role="status">
          <span>{notice}</span>
          {cartHere && itemCount > 0 && (
            <Link to="/cart" className="cart-bar-link">
              {itemCount} item(s) in your cart · Go to cart →
            </Link>
          )}
        </div>
      )}
    </>
  )
}
