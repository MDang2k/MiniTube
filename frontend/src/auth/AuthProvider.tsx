import { useQueryClient } from '@tanstack/react-query'
import { useMemo, useSyncExternalStore, type ReactNode } from 'react'
import { clearToken, getToken, setToken, subscribe } from './tokenStore'
import { AuthContext, type AuthContextValue } from './useAuth'

export function AuthProvider({ children }: { children: ReactNode }) {
  // Re-renders whenever tokenStore changes, including when the fetch wrapper clears an expired token.
  const token = useSyncExternalStore(subscribe, getToken)
  const queryClient = useQueryClient()

  const value = useMemo<AuthContextValue>(
    () => ({
      isLoggedIn: token !== null,
      login: setToken,
      logout: () => {
        clearToken()
        // Drop every cached response, so the next user never sees the previous user's data.
        queryClient.clear()
      },
    }),
    [token, queryClient],
  )

  return <AuthContext value={value}>{children}</AuthContext>
}
