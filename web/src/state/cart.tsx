import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import type { Dish } from '../api/types'

// The same limits the API checks (US-10), so the cart never builds an order that would get a 400.
export const maxDishesPerOrder = 20
export const maxQuantity = 10

export interface CartLine {
  dish: Dish
  quantity: number
}

export interface Cart {
  restaurantId: string
  restaurantName: string
  lines: CartLine[]
}

interface CartContextValue {
  cart: Cart | null
  itemCount: number
  subtotal: number
  /** Adds one of the dish. Returns a reason when it can't, such as a dish from another restaurant. */
  add: (dish: Dish, restaurantName: string) => string | null
  setQuantity: (dishId: string, quantity: number) => void
  remove: (dishId: string) => void
  clear: () => void
}

const CartContext = createContext<CartContextValue | null>(null)

export function CartProvider({ children }: { children: ReactNode }) {
  const [cart, setCart] = useState<Cart | null>(null)

  const add = useCallback(
    (dish: Dish, restaurantName: string): string | null => {
      if (cart && cart.restaurantId !== dish.restaurantId) {
        return `Your cart has dishes from ${cart.restaurantName}. An order comes from one restaurant: empty the cart first.`
      }
      const existing = cart?.lines.find(line => line.dish.id === dish.id)
      if (existing && existing.quantity >= maxQuantity) return `At most ${maxQuantity} of one dish.`
      if (!existing && (cart?.lines.length ?? 0) >= maxDishesPerOrder) return `At most ${maxDishesPerOrder} different dishes.`

      setCart(current => {
        const base = current ?? { restaurantId: dish.restaurantId, restaurantName, lines: [] }
        const lines = base.lines.some(line => line.dish.id === dish.id)
          ? base.lines.map(line => (line.dish.id === dish.id ? { ...line, quantity: line.quantity + 1 } : line))
          : [...base.lines, { dish, quantity: 1 }]
        return { ...base, lines }
      })
      return null
    },
    [cart],
  )

  const setQuantity = useCallback((dishId: string, quantity: number) => {
    const clamped = Math.min(maxQuantity, Math.max(1, Math.round(quantity)))
    setCart(current =>
      current && { ...current, lines: current.lines.map(line => (line.dish.id === dishId ? { ...line, quantity: clamped } : line)) },
    )
  }, [])

  const remove = useCallback((dishId: string) => {
    setCart(current => {
      if (!current) return null
      const lines = current.lines.filter(line => line.dish.id !== dishId)
      return lines.length ? { ...current, lines } : null
    })
  }, [])

  const clear = useCallback(() => setCart(null), [])

  const value = useMemo(() => {
    const lines = cart?.lines ?? []
    return {
      cart,
      itemCount: lines.reduce((sum, line) => sum + line.quantity, 0),
      subtotal: lines.reduce((sum, line) => sum + line.quantity * line.dish.price, 0),
      add,
      setQuantity,
      remove,
      clear,
    }
  }, [cart, add, setQuantity, remove, clear])

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>
}

// oxlint-disable-next-line react/only-export-components -- the hook belongs with its provider
export function useCart(): CartContextValue {
  const context = useContext(CartContext)
  if (!context) throw new Error('useCart must be used inside CartProvider')
  return context
}
