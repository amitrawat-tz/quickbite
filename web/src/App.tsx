import { useEffect, useRef } from 'react'
import { BrowserRouter, Navigate, NavLink, Outlet, Route, Routes, useLocation, useNavigate, useNavigationType } from 'react-router-dom'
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

const titles: Record<string, string> = { restaurants: 'Restaurants', cart: 'Cart', orders: 'Orders', manage: 'Manage' }

/** What a full page load would do: name the page, start at the top, and move keyboard focus to the new content. */
function usePageChange() {
  const { pathname } = useLocation()
  const isBackOrForward = useNavigationType() === 'POP'
  const previous = useRef(pathname)
  useEffect(() => {
    const title = titles[pathname.split('/')[1]]
    document.title = title ? `${title} · QuickBite` : 'QuickBite'
    if (previous.current === pathname) return
    previous.current = pathname
    if (!isBackOrForward) window.scrollTo(0, 0)
    document.getElementById('main')?.focus({ preventScroll: true })
  }, [pathname, isBackOrForward])
}

function Layout() {
  usePageChange()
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
      <a className="skip" href="#main">
        Skip to content
      </a>
      <header className="topbar">
        <div className="topbar-in">
          <NavLink to="/" className="brand">
            QuickBite
          </NavLink>
          {session?.role === 'customer' && (
            <nav aria-label="Main">
              <NavLink to="/restaurants">Restaurants</NavLink>
              <NavLink to="/orders">My orders</NavLink>
              <NavLink to="/cart">
                Cart
                {itemCount > 0 && <span className="count">{itemCount}</span>}
              </NavLink>
            </nav>
          )}
          {session?.role === 'manager' && (
            <nav aria-label="Main">
              <NavLink to="/manage">{session.restaurant.name}</NavLink>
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
        </div>
      </header>
      <main id="main" tabIndex={-1}>
        <Outlet />
      </main>
    </>
  )
}
