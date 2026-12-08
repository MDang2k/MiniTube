import { clearToken, getAccessToken, getToken } from '../auth/tokenStore'
import type { ProblemDetails } from './types'

/** Thrown for any non-2xx response. */
export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null) {
    super(problem?.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

interface ApiOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  /** Sent as JSON. */
  body?: unknown
}

/**
 * Calls the MiniTube API through the gateway. Adds the bearer token when logged in, sends and
 * parses JSON, and throws ApiError for non-2xx responses. Use `api<void>` for responses without a body.
 */
export async function api<T>(path: string, options: ApiOptions = {}): Promise<T> {
  const token = getAccessToken()
  const headers: Record<string, string> = {}
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  if (token !== null) headers.Authorization = `Bearer ${token}`

  const response = await fetch(path, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  // We are logged in but the API says 401 (token expired, or the user is gone): log out and start again.
  // A 401 while logged out (e.g. a wrong password on login) is a normal error for the caller.
  if (response.status === 401 && getToken() !== null) {
    clearToken()
    window.location.assign('/login')
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readProblem(response))
  }

  const text = await response.text()
  // The response is trusted to match T: the types in types.ts mirror docs/ARCHITECTURE.md.
  return (text === '' ? undefined : JSON.parse(text)) as T
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  const contentType = response.headers.get('Content-Type') ?? ''
  if (!contentType.includes('json')) return null
  return (await response.json()) as ProblemDetails
}

/**
 * Validation messages for one form field from a 400 response. Matches keys that start with the
 * field name, case-insensitively, so "Password" also picks up Identity codes like "PasswordTooShort".
 */
export function fieldErrors(error: Error | null, field: string): string[] {
  if (!(error instanceof ApiError) || error.problem?.errors === undefined) return []
  const prefix = field.toLowerCase()
  return Object.entries(error.problem.errors)
    .filter(([key]) => key.toLowerCase().startsWith(prefix))
    .flatMap(([, messages]) => messages)
}
