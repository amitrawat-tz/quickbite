import { BrowserRouter, Navigate, NavLink, Outlet, Route, Routes, useNavigate } from 'react-router-dom'
import { CartProvider, useCart } from './state/cart'
import { SessionProvider, useSession } from './state/session'
import WelcomePage from './pages/WelcomePage'
import RestaurantsPage from './pages/RestaurantsPage'
import MenuPage from './pages/MenuPage'
import CartPage from './pages/CartPage'
import OrderPage from './pages/OrderPage'
import OrderHistoryPage from './pages/OrderHistoryPage'
import ManagePage from './pages/ManagePage'

export default function App() {
  return (
    <SessionProvider>
      <CartProvider>
        <BrowserRouter>
          <Routes>
            <Route element={<Layout />}>
              <Route index element={<WelcomePage />} />
              <Route element={<RequireRole role="customer" />}>
                <Route path="restaurants" element={<RestaurantsPage />} />
                <Route path="restaurants/:restaurantId" element={<MenuPage />} />
                <Route path="cart" element={<CartPage />} />
                <Route path="orders" element={<OrderHistoryPage />} />
              </Route>
              <Route element={<RequireRole role="manager" />}>
                <Route path="manage" element={<ManagePage />} />
              </Route>
              <Route path="orders/:orderId" element={<OrderPage />} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Route>
          </Routes>
        </BrowserRouter>
      </CartProvider>
    </SessionProvider>
  )
}

function RequireRole({ role }: { role: 'customer' | 'manager' }) {
  const { session } = useSession()
  return session?.role === role ? <Outlet /> : <Navigate to="/" replace />
}

function Layout() {
  const { session, signOut } = useSession()
  const { itemCount, clear } = useCart()
  const navigate = useNavigate()

  const leave = () => {
    clear()
    signOut()
    navigate('/')
  }

  return (
    <>
      <header className="topbar">
        <NavLink to="/" className="brand">
          QuickBite
        </NavLink>
        {session?.role === 'customer' && (
          <nav>
            <NavLink to="/restaurants">Restaurants</NavLink>
            <NavLink to="/orders" end>
              My orders
            </NavLink>
            <NavLink to="/cart">Cart{itemCount > 0 && <span className="count">{itemCount}</span>}</NavLink>
          </nav>
        )}
        {session?.role === 'manager' && (
          <nav>
            <NavLink to="/manage">Manage {session.restaurant.name}</NavLink>
          </nav>
        )}
        {session && (
          <div className="who">
            <span>{session.role === 'customer' ? session.customer.fullName : 'Restaurant manager'}</span>
            <button className="link" onClick={leave}>
              Switch user
            </button>
          </div>
        )}
      </header>
      <main>
        <Outlet />
      </main>
    </>
  )
}
