import { Link, Route, Routes } from 'react-router'
import ExercisePage from './pages/ExercisePage.tsx'
import SearchPage from './pages/SearchPage.tsx'

export default function App() {
  return (
    <>
      <header className="topbar">
        <Link to="/" className="brand">Gym Market</Link>
      </header>
      <main className="page">
        <Routes>
          <Route path="/" element={<SearchPage />} />
          <Route path="/ejercicios/:id" element={<ExercisePage />} />
          <Route path="*" element={<p className="notice">Esta página no existe.</p>} />
        </Routes>
      </main>
    </>
  )
}
