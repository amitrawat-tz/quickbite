// The shapes the QuickBite API sends and receives (see /openapi/v1.json).

export type DishCategory = 'Starter' | 'MainCourse' | 'Dessert' | 'Beverage'
export const dishCategories: DishCategory[] = ['Starter', 'MainCourse', 'Dessert', 'Beverage']

export type OrderStatus = 'Placed' | 'Preparing' | 'OutForDelivery' | 'Delivered' | 'Cancelled'
export const orderStatuses: OrderStatus[] = ['Placed', 'Preparing', 'OutForDelivery', 'Delivered', 'Cancelled']

export type SortDirection = 'asc' | 'desc'

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface Restaurant {
  id: string
  name: string
  city: string
  isOpen: boolean
  joinedAt: string
}

export interface RestaurantDetails extends Restaurant {
  availableDishCount: number
}

export interface Dish {
  id: string
  restaurantId: string
  name: string
  description: string | null
  price: number
  category: DishCategory
  isAvailable: boolean
  isVegetarian: boolean
}

export interface DishInput {
  name: string
  description: string | null
  price: number
  category: DishCategory
  isVegetarian: boolean
}

export interface Customer {
  id: string
  fullName: string
  email: string
  phone: string
  joinedAt: string
}

export interface OrderLine {
  dishId: string
  dishName: string
  unitPrice: number
  quantity: number
  lineTotal: number
}

export interface OrderDetails {
  id: string
  status: OrderStatus
  restaurantId: string
  restaurantName: string
  customerId: string
  customerName: string
  placedAt: string
  statusChangedAt: string
  lines: OrderLine[]
  subtotal: number
  deliveryFee: number
  total: number
  cancellationReason: string | null
  cancelledAt: string | null
}

export interface OrderSummary {
  id: string
  restaurantId: string
  restaurantName: string
  dishCount: number
  total: number
  status: OrderStatus
  placedAt: string
}

export interface RestaurantOrderSummary {
  id: string
  customerId: string
  customerName: string
  dishCount: number
  total: number
  status: OrderStatus
  placedAt: string
  statusChangedAt: string
}

export interface OrderStatusChange {
  id: string
  status: OrderStatus
  statusChangedAt: string
}

/** One dish that stopped an order (422), listed in the problem's `problemDishes`. */
export interface ProblemDish {
  dishId: string
  dishName: string | null
  reason: 'NotFound' | 'DifferentRestaurant' | 'Unavailable'
}

/** RFC 9457 problem details, as every API error is returned. */
export interface Problem {
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
  problemDishes?: ProblemDish[]
}
