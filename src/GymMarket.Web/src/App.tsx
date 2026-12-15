import { Link, Route, Routes, useNavigate } from 'react-router'
import { logout } from './api.ts'
import { AdminContext, useAdminSession } from './auth.tsx'
import ExerciseFormPage from './pages/ExerciseFormPage.tsx'
import ExercisePage from './pages/ExercisePage.tsx'
import LoginPage from './pages/LoginPage.tsx'
import SearchPage from './pages/SearchPage.tsx'

export default function App() {
  const admin = useAdminSession()
  const navigate = useNavigate()

  const signOut = async () => {
    await logout()
    admin.refresh()
    navigate('/')
  }

  return (
    <AdminContext.Provider value={admin}>
      <header className="topbar">
        <Link to="/" className="brand">Gym Market</Link>
        {admin.userName && <button onClick={signOut}>Salir</button>}
      </header>
      <main className="page">
        <Routes>
          <Route path="/" element={<SearchPage />} />
          <Route path="/ejercicios/:id" element={<ExercisePage />} />
          <Route path="/admin/login" element={<LoginPage />} />
          <Route path="/admin/ejercicios/nuevo" element={<ExerciseFormPage />} />
          <Route path="/admin/ejercicios/:id/editar" element={<ExerciseFormPage />} />
          <Route path="*" element={<p className="notice">Esta página no existe. <Link to="/">Ver los ejercicios</Link></p>} />
        </Routes>
      </main>
    </AdminContext.Provider>
  )
}
