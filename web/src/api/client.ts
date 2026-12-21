import type { Problem } from './types'

/** An error response from the API, carrying its problem details (400, 404, 409, 422, 500). */
export class ApiError extends Error {
  readonly status: number
  readonly problem: Problem

  constructor(status: number, problem: Problem) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

type QueryValue = string | number | boolean | null | undefined

/** Builds "?a=1&b=x", leaving out empty values so the API applies its defaults. */
export function queryString(params: Record<string, QueryValue>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      search.set(key, String(value))
    }
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}

export async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, {
      method,
      headers: body === undefined ? { Accept: 'application/json' } : { Accept: 'application/json', 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, { title: 'The QuickBite API cannot be reached.', detail: 'Check that the API is running, then try again.' })
  }

  const text = await response.text()
  const json: unknown = text ? safeParse(text) : undefined

  if (!response.ok) {
    const problem = (typeof json === 'object' && json !== null ? json : { title: response.statusText }) as Problem
    throw new ApiError(response.status, problem)
  }
  return json as T
}

function safeParse(text: string): unknown {
  try {
    return JSON.parse(text)
  } catch {
    return { title: text }
  }
}
