import { useEffect, useLayoutEffect, useState } from 'react'
import { Link, useLocation, useNavigationType, useSearchParams } from 'react-router'
import { getEquipment, getMuscles, mediaUrl, searchExercises } from '../api.ts'
import { useAdmin } from '../auth.tsx'
import { lastResults, lastScrollY, rememberResults, rememberScroll, rememberSearch } from '../searchMemory.ts'
import type { ExerciseListItem, LookupItem, PagedResult } from '../types.ts'

type State =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'ready'; result: PagedResult<ExerciseListItem> }

// An empty grey box reads as a broken image: say whether there is no photo or it failed to load.
function Thumbnail({ mediaId }: { mediaId: number | null }) {
  const [failed, setFailed] = useState(false)
  if (!mediaId) return <div className="placeholder">Sin foto</div>
  if (failed) return <div className="placeholder">No se pudo cargar la imagen</div>
  return <img src={mediaUrl(mediaId)} alt="" loading="lazy" onError={() => setFailed(true)} />
}

export default function SearchPage() {
  const [params, setParams] = useSearchParams()
  const { search } = useLocation()
  const navigationType = useNavigationType()
  const { userName } = useAdmin()

  useEffect(() => rememberSearch(search), [search])
  const q = params.get('q') ?? ''
  const muscleId = Number(params.get('muscle')) || undefined
  const equipmentId = Number(params.get('equipment')) || undefined
  const page = Number(params.get('page')) || 1

  const [text, setText] = useState(q)
  const [shownQ, setShownQ] = useState(q)
  const [muscles, setMuscles] = useState<LookupItem[]>([])
  const [equipment, setEquipment] = useState<LookupItem[]>([])
  const [attempt, setAttempt] = useState(0)
  const key = JSON.stringify([q, muscleId, equipmentId, page, attempt])
  const [loaded, setLoaded] = useState<{ key: string; state: State } | undefined>(() =>
    lastResults?.key === key ? { key, state: { status: 'ready', result: lastResults.result } } : undefined)

  // Back/forward changes q in the URL: show it in the search box.
  if (q !== shownQ) {
    setShownQ(q)
    if (text.trim() !== q) setText(q)
  }

  // The last answer stays on screen until the next one arrives: an emptied list makes the page jump on every change.
  const state: State = loaded?.state ?? { status: 'loading' }
  const busy = loaded?.key !== key

  // Changing the search or a filter always goes back to page 1.
  const update = (changes: Record<string, string | undefined>, replace = false) => {
    setParams(current => {
      const next = new URLSearchParams(current)
      for (const [key, value] of Object.entries(changes)) {
        if (value) next.set(key, value)
        else next.delete(key)
      }
      if (!('page' in changes)) next.delete('page')
      return next
    }, { replace })
  }

  const filtered = Boolean(q || muscleId || equipmentId)
  const clearFilters = () => {
    setText('')
    update({ q: undefined, muscle: undefined, equipment: undefined })
  }

  const goToPage = (next: number) => {
    update({ page: String(next) })
    window.scrollTo(0, 0)
  }

  useEffect(() => {
    if (text.trim() === q) return
    // Replaces the history entry: Back must not walk through every half-typed word.
    const timer = setTimeout(() => update({ q: text.trim() || undefined }, true), 300)
    return () => clearTimeout(timer)
    // search is a dependency so that a pending timer never runs with the parameters of an older URL:
    // setParams builds on the URL of the render that created it, and would undo a filter picked meanwhile.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [text, search])

  // Reintentar loads the filters again too: they fail together with the list when the API is down.
  useEffect(() => {
    getMuscles().then(setMuscles).catch(() => setMuscles([]))
    getEquipment().then(setEquipment).catch(() => setEquipment([]))
  }, [attempt])

  useEffect(() => {
    let current = true
    searchExercises({ q, muscleId, equipmentId, page })
      .then(result => {
        if (!current) return
        setLoaded({ key, state: { status: 'ready', result } })
        rememberResults(key, result)
      })
      .catch(() => current && setLoaded({ key, state: { status: 'error' } }))
    return () => {
      current = false
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key])

  // The remembered results are on screen from the first render: Back returns to where the list was left,
  // any other way in starts at the top. Without them the page is short and the browser handles the scroll.
  useLayoutEffect(() => {
    if (loaded) window.scrollTo(0, navigationType === 'POP' ? lastScrollY : 0)
    return () => rememberScroll(window.scrollY)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const lastPage = state.status === 'ready' ? Math.max(1, Math.ceil(state.result.total / state.result.pageSize)) : 1

  return (
    <section>
      <div className="filters">
        <input
          type="search"
          placeholder="Buscar ejercicio…"
          aria-label="Buscar ejercicio"
          value={text}
          onChange={e => setText(e.target.value)}
        />
        <label>
          Músculo
          <select value={muscleId ?? ''} onChange={e => update({ muscle: e.target.value || undefined })}>
            <option value="">Todos</option>
            {muscles.map(m => <option key={m.id} value={m.id}>{m.name}</option>)}
          </select>
        </label>
        <label>
          Equipamiento
          <select value={equipmentId ?? ''} onChange={e => update({ equipment: e.target.value || undefined })}>
            <option value="">Todos</option>
            {equipment.map(e => <option key={e.id} value={e.id}>{e.name}</option>)}
          </select>
        </label>
        {userName && <Link to="/admin/ejercicios/nuevo" className="button">Nuevo ejercicio</Link>}
      </div>

      {state.status === 'loading' && <p className="notice">Cargando…</p>}

      {state.status === 'error' && (
        <p className="notice" role="alert">
          No se pudo cargar el catálogo. Comprueba que Gym Market está en marcha y vuelve a intentarlo.{' '}
          <button disabled={busy} onClick={() => setAttempt(a => a + 1)}>Reintentar</button>
        </p>
      )}

      {/* The list changes in place: the count is what tells a screen reader, and anyone, that the search answered. */}
      {state.status === 'ready' && (
        <p className="notice summary" role="status">
          {state.result.total > 0
            ? `${state.result.total} ${state.result.total === 1 ? 'ejercicio' : 'ejercicios'}`
            : filtered ? 'Ningún ejercicio coincide con la búsqueda. ' : 'No hay ejercicios.'}
          {state.result.total === 0 && filtered && <button onClick={clearFilters}>Quitar filtros</button>}
        </p>
      )}

      {state.status === 'ready' && state.result.items.length > 0 && (
        <>
          <ul className="grid" aria-busy={busy}>
            {state.result.items.map(item => (
              <li key={item.id}>
                <Link to={`/ejercicios/${item.id}`} state={{ fromList: true }} className="card">
                  <Thumbnail mediaId={item.thumbnailId} />
                  <div className="card-body">
                    <strong>{item.name}</strong>
                    {item.language === 'en' && <span className="badge" title="Sin traducir">EN</span>}
                    <span className="meta">{[item.mainMuscle, item.equipment].filter(Boolean).join(' · ')}</span>
                  </div>
                </Link>
              </li>
            ))}
          </ul>
          <nav className="pager">
            <button disabled={page <= 1} onClick={() => goToPage(page - 1)}>Anterior</button>
            <span>{page} / {lastPage}</span>
            <button disabled={page >= lastPage} onClick={() => goToPage(page + 1)}>Siguiente</button>
          </nav>
        </>
      )}
    </section>
  )
}
