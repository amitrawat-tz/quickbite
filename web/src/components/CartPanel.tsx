import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { orders } from '../api/quickbite'
import { money } from '../format'
import { maxQuantity, useCart } from '../state/cart'
import { useSession } from '../state/session'
import { ErrorPanel, VegMark } from './common'
import { Icon } from './Icon'

/** Minus, quantity, plus. Taking one away from a quantity of 1 removes the dish. */
export function Stepper({ dishId, name, quantity, onRemove }: { dishId: string; name: string; quantity: number; onRemove?: () => void }) {
  const { setQuantity, remove: removeFromCart } = useCart()
  const remove = onRemove ?? (() => removeFromCart(dishId))
  return (
    <div className="stepper" role="group" aria-label={`Quantity of ${name}`}>
      <button
        type="button"
        onClick={() => (quantity > 1 ? setQuantity(dishId, quantity - 1) : remove())}
        aria-label={quantity > 1 ? `One less ${name}` : `Remove ${name}`}
      >
        <Icon name="minus" size={18} />
      </button>
      <span aria-live="polite">{quantity}</span>
      <button
        type="button"
        onClick={() => setQuantity(dishId, quantity + 1)}
        disabled={quantity >= maxQuantity}
        title={quantity >= maxQuantity ? `At most ${maxQuantity} of one dish` : undefined}
        aria-label={`One more ${name}`}
      >
        <Icon name="plus" size={18} />
      </button>
    </div>
  )
}

/** US-10: the running order, on the menu and on the cart page. The API works out the fee and checks every rule again. */
export function CartPanel() {
  const { session } = useSession()
  const { cart, subtotal, clear } = useCart()
  const navigate = useNavigate()
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  if (session?.role !== 'customer') return null
  if (!cart) {
    return (
      <section className="panel cart cart-empty" aria-label="Your cart">
        <Icon name="bag" size={32} />
        <h2>Your cart is empty</h2>
        <p>Add dishes from one restaurant to start an order.</p>
      </section>
    )
  }

  const empty = () => {
    setError(undefined)
    clear()
  }

  const place = async () => {
    setBusy(true)
    setError(undefined)
    try {
      const order = await orders.place(
        session.customer.id,
        cart.restaurantId,
        cart.lines.map(line => ({ dishId: line.dish.id, quantity: line.quantity })),
      )
      clear()
      navigate(`/orders/${order.id}`, { state: { justPlaced: true } })
    } catch (reason) {
      setError(reason)
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel cart" aria-label="Your cart">
      <div className="panel-head">
        <div>
          <h2>Your cart</h2>
          <p>
            From <Link to={`/restaurants/${cart.restaurantId}`}>{cart.restaurantName}</Link>
          </p>
        </div>
        <button className="link" onClick={empty}>
          Empty cart
        </button>
      </div>
      <ul className="cart-lines">
        {cart.lines.map(({ dish, quantity }) => (
          <li key={dish.id}>
            <span className="cart-name">
              <VegMark vegetarian={dish.isVegetarian} />
              {dish.name}
            </span>
            <Stepper dishId={dish.id} name={dish.name} quantity={quantity} />
            <span className="num">{money(dish.price * quantity)}</span>
          </li>
        ))}
      </ul>
      <div className="cart-foot">
        <p className="sum total">
          <span>Subtotal</span>
          <span className="num">{money(subtotal)}</span>
        </p>
        <p className="hint">Any delivery fee is added when you place the order.</p>
        <ErrorPanel error={error} />
        <button className="primary wide" onClick={place} disabled={busy}>
          {busy ? 'Placing order…' : 'Place order'}
        </button>
      </div>
    </section>
  )
}
