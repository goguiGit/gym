import { useEffect, useState, type MouseEvent } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { deleteExercise, getExercise, mediaUrl } from '../api.ts'
import { useAdmin } from '../auth.tsx'
import { lastSearch } from '../searchMemory.ts'
import { levelLabels, type ExerciseDetail, type MediaInfo } from '../types.ts'

type State =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'missing' }
  | { status: 'ready'; exercise: ExerciseDetail }

function credit(media: { licenseAuthor: string | null; license: string | null }) {
  return [media.licenseAuthor, media.license].filter(Boolean).join(' · ')
}

function Photo({ photo, alt }: { photo: MediaInfo; alt: string }) {
  return (
    <figure>
      <img src={mediaUrl(photo.id)} alt={alt} />
      {photo.license && <figcaption>Foto: {credit(photo)}</figcaption>}
    </figure>
  )
}

export default function ExercisePage() {
  const id = Number(useParams().id)
  const [attempt, setAttempt] = useState(0)
  const key = `${id}/${attempt}`
  const [loaded, setLoaded] = useState<{ id: number; key: string; state: State }>()
  const state: State = loaded?.id === id ? loaded.state : { status: 'loading' }
  const { userName } = useAdmin()
  const navigate = useNavigate()
  const [deleteFailed, setDeleteFailed] = useState(false)
  const fromList = Boolean(useLocation().state?.fromList)

  // Opened from the list, Volver goes back in history: the list is where it was left, and the search survives a reload here.
  const back = (event: MouseEvent) => {
    if (!fromList || event.ctrlKey || event.metaKey) return
    event.preventDefault()
    navigate(-1)
  }

  const remove = async () => {
    if (!window.confirm('¿Eliminar este ejercicio?')) return
    try {
      await deleteExercise(id)
      navigate(`/${lastSearch}`)
    } catch {
      setDeleteFailed(true)
    }
  }

  useEffect(() => {
    let current = true
    getExercise(id)
      .then(exercise => current && setLoaded({ id, key, state: exercise ? { status: 'ready', exercise } : { status: 'missing' } }))
      .catch(() => current && setLoaded({ id, key, state: { status: 'error' } }))
    return () => {
      current = false
    }
  }, [id, key])

  const backLink = <Link to={`/${lastSearch}`} className="back" onClick={back}>← Volver</Link>

  if (state.status === 'loading') return <p className="notice">Cargando…</p>
  if (state.status === 'error') {
    return (
      <>
        {backLink}
        <p className="notice" role="alert">
          No se pudo cargar el ejercicio. Comprueba que Gym Market está en marcha y vuelve a intentarlo.{' '}
          <button disabled={loaded?.key !== key} onClick={() => setAttempt(a => a + 1)}>Reintentar</button>
        </p>
      </>
    )
  }
  if (state.status === 'missing') return <>{backLink}<p className="notice">Este ejercicio no existe.</p></>

  const { exercise } = state
  const { provenance } = exercise

  return (
    <article className="exercise">
      <title>{`${exercise.name} · Gym Market`}</title>
      {backLink}
      <h1>
        {exercise.name}
        {exercise.language === 'en' && <span className="badge" title="Sin traducir">EN</span>}
      </h1>

      {userName && (
        <div className="actions">
          <Link to={`/admin/ejercicios/${exercise.id}/editar`}>Editar</Link>
          <button onClick={remove}>Eliminar</button>
        </div>
      )}
      {deleteFailed && <p className="error">No se pudo eliminar.</p>}

      {exercise.gif && <img className="gif" src={mediaUrl(exercise.gif.id)} alt={`Animación de ${exercise.name}`} />}

      {exercise.photos.length > 0 && (
        <div className="gallery">
          {exercise.photos.map((photo, index) => <Photo key={photo.id} photo={photo} alt={`${exercise.name}, foto ${index + 1}`} />)}
        </div>
      )}

      {!exercise.gif && exercise.photos.length === 0 && <p className="notice">Este ejercicio todavía no tiene fotos.</p>}

      <dl className="facts">
        {exercise.mainMuscle && (<><dt>Músculo principal</dt><dd>{exercise.mainMuscle.name}</dd></>)}
        {exercise.secondaryMuscles.length > 0 && (
          <><dt>Músculos secundarios</dt><dd>{exercise.secondaryMuscles.map(m => m.name).join(', ')}</dd></>
        )}
        <dt>Equipamiento</dt><dd>{exercise.equipment.name}</dd>
        {exercise.level && (<><dt>Nivel</dt><dd>{levelLabels[exercise.level]}</dd></>)}
      </dl>

      {exercise.description && <p className="steps">{exercise.description}</p>}

      {provenance.source === 'Wger' && (
        <p className="attribution">
          Fuente: <a href={provenance.sourceUrl ?? 'https://wger.de'} target="_blank" rel="noreferrer">wger.de</a>
          {provenance.licenseAuthor && <> · Autor: {provenance.licenseAuthor}</>}
          {provenance.license && <> · Licencia: {provenance.license}</>}
        </p>
      )}
    </article>
  )
}
