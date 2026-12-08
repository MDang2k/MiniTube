import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router'
import { api } from '../api/client'
import type { Me } from '../api/types'
import { useAuth } from '../auth/useAuth'

export function Header() {
  const { isLoggedIn, logout } = useAuth()
  const navigate = useNavigate()

  // Only asks the API while logged in. The display name comes from Identity, not from decoding the token.
  const me = useQuery({
    queryKey: ['me'],
    queryFn: () => api<Me>('/api/auth/me'),
    enabled: isLoggedIn,
  })

  return (
    <header className="header">
      <Link to="/" className="brand">
        MiniTube
      </Link>
      <nav>
        {isLoggedIn ? (
          <>
            <span>
              Logged in as <strong>{me.data?.displayName ?? '…'}</strong>
            </span>
            <button
              type="button"
              onClick={() => {
                logout()
                void navigate('/')
              }}
            >
              Log out
            </button>
          </>
        ) : (
          <>
            <Link to="/login">Log in</Link>
            <Link to="/register">Register</Link>
          </>
        )}
      </nav>
    </header>
  )
}
