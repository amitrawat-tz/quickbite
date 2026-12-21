import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { orders } from '../api/quickbite'
import { Empty, ErrorPanel, VegMark } from '../components/common'
import { money } from '../format'
import { maxQuantity, useCart } from '../state/cart'
import { useSession } from '../state/session'

// US-10: place the order. The API works out the delivery fee and the total, and checks every rule again.
export default function CartPage() {
  const { session } = useSession()
  const { cart, subtotal, setQuantity, remove, clear } = useCart()
  const navigate = useNavigate()
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  if (session?.role !== 'customer') return null
  if (!cart) {
    return (
      <>
        <h1>Your cart</h1>
        <Empty>
          Your cart is empty. <Link to="/restaurants">Find a restaurant →</Link>
        </Empty>
      </>
    )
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
    <>
      <h1>Your cart</h1>
      <p className="muted">
        From <Link to={`/restaurants/${cart.restaurantId}`}>{cart.restaurantName}</Link>
      </p>
      <table className="table">
        <thead>
          <tr>
            <th>Dish</th>
            <th>Price</th>
            <th>Quantity</th>
            <th className="num">Line total</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {cart.lines.map(({ dish, quantity }) => (
            <tr key={dish.id}>
              <td>
                {dish.isVegetarian && <VegMark />} {dish.name}
              </td>
              <td>{money(dish.price)}</td>
              <td>
                <div className="stepper">
                  <button onClick={() => setQuantity(dish.id, quantity - 1)} disabled={quantity <= 1} aria-label="One less">
                    −
                  </button>
                  <span>{quantity}</span>
                  <button onClick={() => setQuantity(dish.id, quantity + 1)} disabled={quantity >= maxQuantity} aria-label="One more">
                    +
                  </button>
                </div>
              </td>
              <td className="num">{money(dish.price * quantity)}</td>
              <td>
                <button className="link" onClick={() => remove(dish.id)}>
                  Remove
                </button>
              </td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr>
            <td colSpan={3}>Subtotal</td>
            <td className="num">{money(subtotal)}</td>
            <td />
          </tr>
        </tfoot>
      </table>
      <p className="muted small">The delivery fee is added when you place the order. It's free from ₹500 with the default settings.</p>
      <ErrorPanel error={error} />
      <div className="actions">
        <button className="link" onClick={clear}>
          Empty cart
        </button>
        <button className="primary" onClick={place} disabled={busy}>
          {busy ? 'Placing…' : 'Place order'}
        </button>
      </div>
    </>
  )
}
