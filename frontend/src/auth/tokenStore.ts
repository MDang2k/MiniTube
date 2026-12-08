import type { LoginResponse } from '../api/types'

// The access token lives here: in memory, copied to sessionStorage so a page refresh keeps you
// logged in, while closing the tab logs you out. Plain module (not React) so the fetch wrapper can
// read it too; React components subscribe through useSyncExternalStore (see AuthProvider).
//
// Trade-off: JavaScript can read sessionStorage, so an XSS bug could steal the token. An HttpOnly
// cookie would prevent that but needs CSRF protection; see docs/ARCHITECTURE.md.

const storageKey = 'minitube.token'
const listeners = new Set<() => void>()

let current: LoginResponse | null = loadFromStorage()

function isExpired(token: LoginResponse): boolean {
  return new Date(token.expiresAt).getTime() <= Date.now()
}

function loadFromStorage(): LoginResponse | null {
  const raw = sessionStorage.getItem(storageKey)
  if (raw === null) return null

  const token = JSON.parse(raw) as LoginResponse
  if (isExpired(token)) {
    sessionStorage.removeItem(storageKey)
    return null
  }
  return token
}

function notify(): void {
  listeners.forEach((listener) => listener())
}

/** The current token, or null. Stable between changes, so it is safe as a useSyncExternalStore snapshot. */
export function getToken(): LoginResponse | null {
  return current
}

/** The bearer token to send, or null when logged out or expired. */
export function getAccessToken(): string | null {
  if (current === null || isExpired(current)) return null
  return current.accessToken
}

export function setToken(token: LoginResponse): void {
  current = token
  sessionStorage.setItem(storageKey, JSON.stringify(token))
  notify()
}

export function clearToken(): void {
  current = null
  sessionStorage.removeItem(storageKey)
  notify()
}

export function subscribe(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}
