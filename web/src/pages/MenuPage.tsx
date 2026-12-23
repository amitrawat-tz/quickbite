import { useState } from 'react'
import { flushSync } from 'react-dom'
import { Link, useParams } from 'react-router-dom'
import { dishes, restaurants, type MenuFilter } from '../api/quickbite'
import { dishCategories, type Dish, type DishCategory } from '../api/types'
import { Empty, ErrorPanel, Loading, OpenBadge, Pager, VegMark } from '../components/common'
import { CartPanel, Stepper } from '../components/CartPanel'
import { Icon } from '../components/Icon'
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
  const { add, remove, clear, cart, itemCount, subtotal } = useCart()
  const [notice, setNotice] = useState<string | null>(null)

  const change = (next: Partial<MenuFilter>) => setFilter(current => ({ ...current, ...next, page: next.page ?? 1 }))

  const addToCart = (dish: Dish) => {
    swapControl(dish, () => setNotice(add(dish, restaurant.data?.name ?? '')))
  }

  // Add and the quantity buttons replace each other, so keyboard focus moves to whichever is now there.
  const swapControl = (dish: Dish, change: () => void) => {
    flushSync(change)
    document.querySelector<HTMLElement>(`[data-dish="${dish.id}"] .dish-foot button:last-of-type`)?.focus()
  }

  if (restaurant.error) return <ErrorPanel error={restaurant.error} />
  const details = restaurant.data
  const inCart = (dish: Dish) => cart?.lines.find(line => line.dish.id === dish.id)

  return (
    <div className="with-cart">
      <div>
        <Link to="/restaurants" className="back">
          <Icon name="back" size={18} /> Restaurants
        </Link>
        {details && (
          <div className="page-head">
            <div>
              <h1>{details.name}</h1>
              <p>
                {details.city} · {details.availableDishCount} {details.availableDishCount === 1 ? 'dish' : 'dishes'} available
              </p>
            </div>
            <OpenBadge isOpen={details.isOpen} />
          </div>
        )}
        {details && !details.isOpen && <div className="notice">This restaurant is closed, so it isn't taking orders right now.</div>}

        <div className="filters menu-filters">
          <select aria-label="Category" value={filter.category ?? ''} onChange={e => change({ category: (e.target.value || undefined) as DishCategory | undefined })}>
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
            <input type="number" min="1" step="1" aria-label="Highest price in rupees" placeholder="Max price ₹" value={maxPrice} onChange={e => setMaxPrice(e.target.value)} />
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
            aria-label="Sort by"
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
        <Loading loading={menu.loading} hasData={!!menu.data}>
          {menu.data?.items.length === 0 && <Empty>No dishes match these filters.</Empty>}
          <div className="grid">
            {menu.data?.items.map(dish => (
              <article key={dish.id} data-dish={dish.id} className={`dish ${dish.isAvailable ? '' : 'unavailable'}`}>
                <h2>
                  <VegMark vegetarian={dish.isVegetarian} />
                  {dish.name}
                </h2>
                <p className="hint">{categoryLabel(dish.category)}</p>
                {dish.description && <p className="desc">{dish.description}</p>}
                <div className="dish-foot">
                  <strong className="num">{money(dish.price)}</strong>
                  {inCart(dish) ? (
                    <Stepper
                      dishId={dish.id}
                      name={dish.name}
                      quantity={inCart(dish)!.quantity}
                      onRemove={() => swapControl(dish, () => remove(dish.id))}
                    />
                  ) : (
                    <button
                      className="primary"
                      aria-label={dish.isAvailable ? `Add ${dish.name}` : `${dish.name} is sold out`}
                      disabled={!dish.isAvailable || !details?.isOpen}
                      title={!dish.isAvailable ? 'Not available right now' : !details?.isOpen ? 'The restaurant is closed' : undefined}
                      onClick={() => addToCart(dish)}
                    >
                      {dish.isAvailable ? 'Add' : 'Sold out'}
                    </button>
                  )}
                </div>
              </article>
            ))}
          </div>
          <Pager result={menu.data} onPage={page => change({ page })} />
        </Loading>
      </div>
      <aside>
        <CartPanel />
      </aside>
      {/* Fixed to the bottom of the window, so nothing moves under the pointer. */}
      <div className="dock">
        {notice && cart && (
          <div className="toast" role="alert">
            <span>{notice}</span>
            {cart.restaurantId !== restaurantId && <button onClick={clear}>Empty cart</button>}
            <button className="icon-button" onClick={() => setNotice(null)} aria-label="Dismiss">
              <Icon name="close" />
            </button>
          </div>
        )}
        {itemCount > 0 && (
          <Link to="/cart" className="cart-bar">
            <span>
              {itemCount} {itemCount === 1 ? 'item' : 'items'} · {money(subtotal)}
            </span>
            <span>
              View cart <Icon name="next" size={18} />
            </span>
          </Link>
        )}
      </div>
    </div>
  )
}
