export type User = { email: string; roles: string[] }

// Uses the API's cookie login (ASP.NET Core Identity application cookie). Requests go through the Vite
// proxy (/api -> API), so the auth cookie is same-origin and sent automatically.

export async function login(email: string, password: string): Promise<void> {
  const response = await fetch('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  })
  if (response.status === 401) throw new Error('Invalid email or password')
  if (response.status === 429) throw new Error('Too many login attempts. Please wait a minute and try again.')
  if (!response.ok) throw new Error(`Login failed (${response.status})`)
}

export async function logout(): Promise<void> {
  const response = await fetch('/api/auth/logout', { method: 'POST' })
  // 401 means the session had already expired – the user is logged out either way.
  if (!response.ok && response.status !== 401) {
    throw new Error(`Logout failed (${response.status})`)
  }
}

/** Returns the logged-in user, or null if not logged in. */
export async function getCurrentUser(): Promise<User | null> {
  const response = await fetch('/api/auth/me')
  if (response.status === 401) return null
  if (!response.ok) throw new Error(`Could not load user (${response.status})`)
  return response.json()
}
