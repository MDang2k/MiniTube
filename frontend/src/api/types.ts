// Request and response types of the MiniTube API, written by hand from docs/ARCHITECTURE.md.
// Keep them in step with that file.

// ---- Identity (/api/auth)

export interface RegisterRequest {
  email: string
  password: string
  displayName: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  accessToken: string
  /** ISO 8601 date-time in UTC. */
  expiresAt: string
}

export interface Me {
  id: string
  email: string
  displayName: string
}

// ---- Errors

/** RFC 9457 problem details, the body of 4xx/5xx responses. */
export interface ProblemDetails {
  title?: string
  status?: number
  detail?: string
  /** Validation errors (400): field or error code → messages. */
  errors?: Record<string, string[]>
}
