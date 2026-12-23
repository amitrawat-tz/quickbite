import type { DishCategory, OrderStatus } from './api/types'

const rupees = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

export const money = (amount: number) => rupees.format(amount)
const date = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' })
export const day = (iso: string) => date.format(new Date(iso))
export const when = (iso: string) => dateTime.format(new Date(iso))

const statusLabels: Record<OrderStatus, string> = {
  Placed: 'Placed',
  Preparing: 'Preparing',
  OutForDelivery: 'Out for delivery',
  Delivered: 'Delivered',
  Cancelled: 'Cancelled',
}

export const statusLabel = (status: OrderStatus) => statusLabels[status]
export const categoryLabel = (category: DishCategory) => (category === 'MainCourse' ? 'Main course' : category)
