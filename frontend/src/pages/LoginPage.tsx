import { useMutation } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { ApiError, api } from '../api/client'
import type { LoginRequest, LoginResponse } from '../api/types'
import { useAuth } from '../auth/useAuth'

export function LoginPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const { isLoggedIn, login } = useAuth()
  const navigate = useNavigate()

  const loginMutation = useMutation({
    mutationFn: (request: LoginRequest) =>
      api<LoginResponse>('/api/auth/login', { method: 'POST', body: request }),
    onSuccess: (token) => {
      login(token)
      void navigate('/')
    },
  })

  if (isLoggedIn && !loginMutation.isSuccess) return <Navigate to="/" replace />

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    loginMutation.mutate({ email, password })
  }

  const error = loginMutation.error
  return (
    <main>
      <h1>Log in</h1>
      <form onSubmit={handleSubmit}>
        <label>
          Email
          <input
            type="email"
            autoComplete="email"
            required
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </label>
        <label>
          Password
          <input
            type="password"
            autoComplete="current-password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </label>
        {error !== null && (
          <p role="alert" className="error">
            {error instanceof ApiError && error.status === 401
              ? 'Wrong email or password.'
              : 'Something went wrong. Please try again.'}
          </p>
        )}
        <button type="submit" disabled={loginMutation.isPending}>
          Log in
        </button>
      </form>
      <p>
        No account yet? <Link to="/register">Register</Link>
      </p>
    </main>
  )
}
