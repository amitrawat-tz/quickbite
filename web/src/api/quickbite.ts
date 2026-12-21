import { queryString, request } from './client'
import type {
  Customer,
  Dish,
  DishCategory,
  DishInput,
  OrderDetails,
  OrderStatus,
  OrderStatusChange,
  OrderSummary,
  PagedResult,
  Restaurant,
  RestaurantDetails,
  RestaurantOrderSummary,
  SortDirection,
} from './types'

interface Paging {
  page?: number
  pageSize?: number
}

// Restaurants (US-01 to US-04)

export interface RestaurantFilter extends Paging {
  city?: string
  isOpen?: boolean
  sortBy?: 'name' | 'joinedAt'
  sortDirection?: SortDirection
}

export const restaurants = {
  browse: (filter: RestaurantFilter) =>
    request<PagedResult<Restaurant>>('GET', `/api/restaurants${queryString({ ...filter })}`),
  get: (id: string) => request<RestaurantDetails>('GET', `/api/restaurants/${id}`),
  create: (name: string, city: string) => request<Restaurant>('POST', '/api/restaurants', { name, city }),
  setOpen: (id: string, isOpen: boolean) => request<Restaurant>('PUT', `/api/restaurants/${id}/status`, { isOpen }),
  orders: (id: string, filter: Paging & { status?: OrderStatus; sortDirection?: SortDirection }) =>
    request<PagedResult<RestaurantOrderSummary>>('GET', `/api/restaurants/${id}/orders${queryString({ ...filter })}`),
}

// Menus (US-05 to US-08, US-15)

export interface MenuFilter extends Paging {
  category?: DishCategory
  maxPrice?: number
  availableOnly?: boolean
  vegetarianOnly?: boolean
  sortBy?: 'name' | 'price'
  sortDirection?: SortDirection
}

export const dishes = {
  browse: (restaurantId: string, filter: MenuFilter) =>
    request<PagedResult<Dish>>('GET', `/api/restaurants/${restaurantId}/dishes${queryString({ ...filter })}`),
  add: (restaurantId: string, dish: DishInput) => request<Dish>('POST', `/api/restaurants/${restaurantId}/dishes`, dish),
  update: (restaurantId: string, dishId: string, dish: DishInput) =>
    request<Dish>('PUT', `/api/restaurants/${restaurantId}/dishes/${dishId}`, dish),
  setAvailable: (restaurantId: string, dishId: string, isAvailable: boolean) =>
    request<Dish>('PUT', `/api/restaurants/${restaurantId}/dishes/${dishId}/availability`, { isAvailable }),
}

// Customers (US-09) and the lookup by email used to "log in"

export const customers = {
  signUp: (fullName: string, email: string, phone: string) =>
    request<Customer>('POST', '/api/customers', { fullName, email, phone }),
  findByEmail: async (email: string) => {
    const page = await request<PagedResult<Customer>>('GET', `/api/customers${queryString({ email, pageSize: 1 })}`)
    return page.items[0] ?? null
  },
  orders: (customerId: string, filter: Paging & { status?: OrderStatus }) =>
    request<PagedResult<OrderSummary>>('GET', `/api/customers/${customerId}/orders${queryString({ ...filter })}`),
}

// Orders (US-10 to US-14, US-16)

export const orders = {
  place: (customerId: string, restaurantId: string, items: { dishId: string; quantity: number }[]) =>
    request<OrderDetails>('POST', '/api/orders', { customerId, restaurantId, items }),
  get: (id: string) => request<OrderDetails>('GET', `/api/orders/${id}`),
  setStatus: (id: string, status: OrderStatus) => request<OrderStatusChange>('PUT', `/api/orders/${id}/status`, { status }),
  cancel: (id: string, reason: string) => request<OrderStatusChange>('POST', `/api/orders/${id}/cancel`, { reason }),
}

/** The one status an order may move to next (US-13), or null when it can't move forward. */
export function nextStatus(status: OrderStatus): OrderStatus | null {
  switch (status) {
    case 'Placed':
      return 'Preparing'
    case 'Preparing':
      return 'OutForDelivery'
    case 'OutForDelivery':
      return 'Delivered'
    default:
      return null
  }
}
