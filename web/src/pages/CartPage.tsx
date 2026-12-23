import { Link } from 'react-router-dom'
import { CartPanel } from '../components/CartPanel'
import { Icon } from '../components/Icon'
import { useCart } from '../state/cart'

// The cart on a page of its own, for phones and the Cart link. The menu shows the same panel beside the dishes.
export default function CartPage() {
  const { cart } = useCart()
  return (
    <div className="narrow">
      <Link to={cart ? `/restaurants/${cart.restaurantId}` : '/restaurants'} className="back">
        <Icon name="back" size={18} /> {cart ? 'Add more dishes' : 'Find a restaurant'}
      </Link>
      <h1 className="visually-hidden">Cart</h1>
      <CartPanel />
    </div>
  )
}
