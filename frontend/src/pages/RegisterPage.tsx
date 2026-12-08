import { useMutation } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { ApiError, api, fieldErrors } from '../api/client'
import type { LoginResponse, RegisterRequest } from '../api/types'
import { useAuth } from '../auth/useAuth'

export function RegisterPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [displayName, setDisplayName] = useState('')
  const { isLoggedIn, login } = useAuth()
  const navigate = useNavigate()

  // Register, then log in with the same details, so the user lands on the home page logged in.
  const registerMutation = useMutation({
    mutationFn: async (request: RegisterRequest) => {
      await api<void>('/api/auth/register', { method: 'POST', body: request })
      return api<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: { email: request.email, password: request.password },
      })
    },
    onSuccess: (token) => {
      login(token)
      void navigate('/')
    },
  })

  if (isLoggedIn && !registerMutation.isSuccess) return <Navigate to="/" replace />

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    registerMutation.mutate({ email, password, displayName })
  }

  const error = registerMutation.error
  return (
    <main>
      <h1>Register</h1>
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
        <FieldErrors messages={fieldErrors(error, 'Email')} />
        <label>
          Password
          <input
            type="password"
            autoComplete="new-password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </label>
        <FieldErrors messages={fieldErrors(error, 'Password')} />
        <label>
          Display name
          <input
            autoComplete="nickname"
            required
            value={displayName}
            onChange={(e) => setDisplayName(e.target.value)}
          />
        </label>
        <FieldErrors messages={fieldErrors(error, 'DisplayName')} />
        {error !== null && <p role="alert" className="error">{summary(error)}</p>}
        <button type="submit" disabled={registerMutation.isPending}>
          Register
        </button>
      </form>
      <p>
        Already registered? <Link to="/login">Log in</Link>
      </p>
    </main>
  )
}

function FieldErrors({ messages }: { messages: string[] }) {
  if (messages.length === 0) return null
  return (
    <ul className="field-errors">
      {messages.map((message) => (
        <li key={message}>{message}</li>
      ))}
    </ul>
  )
}

function summary(error: Error): string {
  if (error instanceof ApiError) {
    if (error.status === 409) return 'That email is already registered.'
    if (error.status === 400) return 'Please fix the problems above.'
  }
  return 'Something went wrong. Please try again.'
}
