import { createContext, use } from 'react'
import type { LoginResponse } from '../api/types'

export interface AuthContextValue {
  isLoggedIn: boolean
  login: (token: LoginResponse) => void
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const auth = use(AuthContext)
  if (auth === null) throw new Error('useAuth must be used inside <AuthProvider>.')
  return auth
}
