import { useState } from "react";

type Props = {
  onLogin: (email: string, password: string) => Promise<void>
}

export function LoginForm({ onLogin }: Props) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  return (
    <article className="login">
      <form
        onSubmit={async (e) => {
          e.preventDefault()
          setError(null)
          setSubmitting(true)
          try {
            await onLogin(email.trim(), password)
          } catch (err) {
            setError((err as Error).message)
            setPassword('')
          } finally {
            setSubmitting(false)
          }
        }}
      >
        <h2>Log in</h2>
        <input aria-label="Email" placeholder="Email" type="email" autoComplete="username"
          required value={email} onChange={(e) => setEmail(e.target.value)} />
        <input aria-label="Password" placeholder="Password" type="password" autoComplete="current-password"
          required value={password} onChange={(e) => setPassword(e.target.value)} />
        <button type="submit" disabled={submitting}>
          {submitting ? 'Logging in…' : 'Log in'}
        </button>
        {error && <p role="alert">{error}</p>}
      </form>
    </article>
  )
}
