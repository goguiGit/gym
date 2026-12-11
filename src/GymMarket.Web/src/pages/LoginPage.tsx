import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { login } from '../api.ts'
import { useAdmin } from '../auth.tsx'

export default function LoginPage() {
  const { refresh } = useAdmin()
  const navigate = useNavigate()
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    try {
      if (await login(userName, password)) {
        refresh()
        navigate('/')
        return
      }
      setError('Usuario o contraseña incorrectos.')
    } catch {
      setError('No se pudo conectar.')
    }
    setBusy(false)
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h1>Entrar</h1>
      <label className="field">
        Usuario
        <input autoComplete="username" required value={userName} onChange={e => setUserName(e.target.value)} />
      </label>
      <label className="field">
        Contraseña
        <input type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
      </label>
      {error && <p className="error" role="alert">{error}</p>}
      <button type="submit" disabled={busy}>Entrar</button>
    </form>
  )
}
