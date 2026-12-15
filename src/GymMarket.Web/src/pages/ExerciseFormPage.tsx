import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react'
import { flushSync } from 'react-dom'
import { Link, useNavigate, useParams } from 'react-router'
import { getEquipment, getExercise, getMuscles, mediaUrl, saveExercise } from '../api.ts'
import { lastSearch } from '../searchMemory.ts'
import { levelLabels, type ExerciseDetail, type LookupItem, type MediaInfo } from '../types.ts'

// Same limits as the API (ExerciseLimits), checked here before uploading.
const MaxPhotos = 5
const MaxPhotoBytes = 20 * 1024 * 1024
const MaxGifBytes = 10 * 1024 * 1024
const TooManyPhotos = 'Máximo 5 fotos por ejercicio.'

interface Fields {
  name: string
  description: string
  language: string
  mainMuscleId: string
  secondaryMuscleIds: string[]
  equipmentId: string
  level: string
}

const emptyFields: Fields = {
  name: '',
  description: '',
  language: 'es',
  mainMuscleId: '',
  secondaryMuscleIds: [],
  equipmentId: '',
  level: '',
}

// shortcut: object URLs are revoked when a file is dropped, not when the page closes; a few blobs at most.
interface Picked {
  file: File
  url: string
}

const pick = (file: File): Picked => ({ file, url: URL.createObjectURL(file) })

// Only Safari can show HEIC; other browsers get the file name instead.
const canPreview = (file: File) => !/\.hei[cf]$/i.test(file.name) && !file.type.startsWith('image/hei')

function FieldError({ messages }: { messages?: string[] }) {
  return messages?.map(message => <p key={message} className="error" role="alert">{message}</p>) ?? null
}

function StoredMedia({ media, removed, onToggle }: { media: MediaInfo; removed: boolean; onToggle(): void }) {
  return (
    <figure className={removed ? 'removed' : undefined}>
      <img src={mediaUrl(media.id)} alt="" />
      <button type="button" aria-pressed={removed} onClick={onToggle}>{removed ? 'Mantener' : 'Quitar'}</button>
    </figure>
  )
}

function PickedMedia({ picked, onDrop }: { picked: Picked; onDrop(): void }) {
  return (
    <figure>
      {canPreview(picked.file)
        ? <img src={picked.url} alt={picked.file.name} />
        : <div className="placeholder file-name">{picked.file.name}</div>}
      <button type="button" onClick={onDrop}>Quitar</button>
    </figure>
  )
}

// The key resets the form when moving between "new" and "edit", which share this component.
export default function ExerciseFormPage() {
  const { id } = useParams()
  return <ExerciseForm key={id ?? 'new'} id={id ? Number(id) : undefined} />
}

function ExerciseForm({ id }: { id?: number }) {
  const navigate = useNavigate()
  const [status, setStatus] = useState<'loading' | 'ready' | 'missing' | 'error'>(id ? 'loading' : 'ready')
  const [muscles, setMuscles] = useState<LookupItem[]>([])
  const [equipment, setEquipment] = useState<LookupItem[]>([])
  const [stored, setStored] = useState<ExerciseDetail>()
  const [fields, setFields] = useState<Fields>(emptyFields)
  const [photos, setPhotos] = useState<Picked[]>([])
  const [gif, setGif] = useState<Picked>()
  const [removed, setRemoved] = useState<number[]>([])
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    getMuscles().then(setMuscles).catch(() => setStatus('error'))
    getEquipment().then(setEquipment).catch(() => setStatus('error'))
  }, [])

  useEffect(() => {
    if (!id) return
    let current = true
    getExercise(id)
      .then(exercise => {
        if (!current) return
        if (!exercise) {
          setStatus('missing')
          return
        }
        setStored(exercise)
        setFields({
          name: exercise.name,
          description: exercise.description ?? '',
          language: exercise.language,
          mainMuscleId: exercise.mainMuscle ? String(exercise.mainMuscle.id) : '',
          secondaryMuscleIds: exercise.secondaryMuscles.map(m => String(m.id)),
          equipmentId: String(exercise.equipment.id),
          level: exercise.level ?? '',
        })
        setStatus('ready')
      })
      .catch(() => current && setStatus('error'))
    return () => {
      current = false
    }
  }, [id])

  const keptPhotos = stored?.photos.filter(p => !removed.includes(p.id)) ?? []
  const set = (key: Exclude<keyof Fields, 'secondaryMuscleIds'>, value: string) => setFields(f => ({ ...f, [key]: value }))

  const toggleSecondary = (muscleId: string) =>
    setFields(f => ({
      ...f,
      secondaryMuscleIds: f.secondaryMuscleIds.includes(muscleId)
        ? f.secondaryMuscleIds.filter(m => m !== muscleId)
        : [...f.secondaryMuscleIds, muscleId],
    }))

  const toggleRemoved = (mediaId: number) =>
    setRemoved(r => (r.includes(mediaId) ? r.filter(m => m !== mediaId) : [...r, mediaId]))

  const addPhotos = (event: ChangeEvent<HTMLInputElement>) => {
    const files = Array.from(event.target.files ?? [])
    event.target.value = ''
    const tooBig = files.filter(f => f.size > MaxPhotoBytes)
    const fits = files.filter(f => f.size <= MaxPhotoBytes)
    const messages = tooBig.map(f => `La foto ${f.name} supera 20 MB.`)
    if (keptPhotos.length + photos.length + fits.length > MaxPhotos) messages.push(TooManyPhotos)
    else setPhotos(p => [...p, ...fits.map(pick)])
    setErrors(e => ({ ...e, photos: messages }))
  }

  const dropPhoto = (picked: Picked) => {
    URL.revokeObjectURL(picked.url)
    setPhotos(p => p.filter(x => x !== picked))
  }

  const chooseGif = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return
    if (file.size > MaxGifBytes) {
      setErrors(e => ({ ...e, gif: ['El GIF supera 10 MB.'] }))
      return
    }
    if (gif) URL.revokeObjectURL(gif.url)
    setGif(pick(file))
    setErrors(e => ({ ...e, gif: [] }))
  }

  const dropGif = () => {
    if (gif) URL.revokeObjectURL(gif.url)
    setGif(undefined)
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (keptPhotos.length + photos.length > MaxPhotos) {
      setErrors({ photos: [TooManyPhotos] })
      return
    }

    const form = new FormData()
    form.set('name', fields.name)
    form.set('description', fields.description)
    form.set('language', fields.language)
    form.set('mainMuscleId', fields.mainMuscleId)
    for (const muscleId of fields.secondaryMuscleIds) {
      if (muscleId !== fields.mainMuscleId) form.append('secondaryMuscleIds', muscleId)
    }
    form.set('equipmentId', fields.equipmentId)
    if (fields.level) form.set('level', fields.level)
    for (const photo of photos) form.append('photos', photo.file, photo.file.name)
    if (gif) form.set('gif', gif.file, gif.file.name)
    for (const mediaId of removed) form.append('removeMediaIds', String(mediaId))

    setBusy(true)
    setErrors({})
    try {
      const result = await saveExercise(form, id)
      if (result.ok) {
        navigate(`/ejercicios/${result.exercise.id}`)
        return
      }
      // The save button is far below the first fields: bring the first error into view.
      flushSync(() => setErrors(result.errors))
      document.querySelector('.error')?.scrollIntoView({ block: 'center' })
    } catch {
      setErrors({ form: ['No se pudo guardar.'] })
    }
    setBusy(false)
  }

  if (status === 'loading') return <p className="notice">Cargando…</p>
  if (status === 'missing') return <p className="notice">Este ejercicio no existe</p>
  if (status === 'error') return <p className="notice">No se pudo cargar.</p>

  return (
    <form className="panel wide" onSubmit={submit}>
      <h1>{id ? 'Editar ejercicio' : 'Nuevo ejercicio'}</h1>

      <label className="field">
        Nombre
        <input required maxLength={200} value={fields.name} onChange={e => set('name', e.target.value)} />
      </label>
      <FieldError messages={errors.name} />

      <label className="field">
        Descripción
        <textarea required rows={6} value={fields.description} onChange={e => set('description', e.target.value)} />
      </label>
      <FieldError messages={errors.description} />

      <label className="field">
        Idioma
        <select value={fields.language} onChange={e => set('language', e.target.value)}>
          <option value="es">Español</option>
          <option value="en">Inglés</option>
        </select>
      </label>
      <FieldError messages={errors.language} />

      <label className="field">
        Músculo principal
        <select required value={fields.mainMuscleId} onChange={e => set('mainMuscleId', e.target.value)}>
          <option value="">Elige…</option>
          {muscles.map(m => <option key={m.id} value={m.id}>{m.name}</option>)}
        </select>
      </label>
      <FieldError messages={errors.mainMuscleId} />

      <fieldset className="field">
        <legend>Músculos secundarios</legend>
        <div className="checks">
          {muscles.filter(m => String(m.id) !== fields.mainMuscleId).map(m => (
            <label key={m.id}>
              <input
                type="checkbox"
                checked={fields.secondaryMuscleIds.includes(String(m.id))}
                onChange={() => toggleSecondary(String(m.id))}
              />
              {m.name}
            </label>
          ))}
        </div>
      </fieldset>
      <FieldError messages={errors.secondaryMuscleIds} />

      <label className="field">
        Equipamiento
        <select required value={fields.equipmentId} onChange={e => set('equipmentId', e.target.value)}>
          <option value="">Elige…</option>
          {equipment.map(e => <option key={e.id} value={e.id}>{e.name}</option>)}
        </select>
      </label>
      <FieldError messages={errors.equipmentId} />

      <label className="field">
        Nivel
        <select value={fields.level} onChange={e => set('level', e.target.value)}>
          <option value="">Sin indicar</option>
          {Object.entries(levelLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
        </select>
      </label>
      <FieldError messages={errors.level} />

      <fieldset className="field">
        <legend>Fotos (hasta 5, máximo 20 MB cada una)</legend>
        <div className="media-edit">
          {stored?.photos.map(p => (
            <StoredMedia key={p.id} media={p} removed={removed.includes(p.id)} onToggle={() => toggleRemoved(p.id)} />
          ))}
          {photos.map(p => <PickedMedia key={p.url} picked={p} onDrop={() => dropPhoto(p)} />)}
        </div>
        <input
          type="file"
          multiple
          accept="image/jpeg,image/png,image/webp,image/heic,.heic"
          aria-label="Añadir fotos"
          onChange={addPhotos}
        />
      </fieldset>
      <FieldError messages={errors.photos} />

      <fieldset className="field">
        <legend>GIF animado (opcional, máximo 10 MB)</legend>
        <div className="media-edit">
          {stored?.gif && !gif && (
            <StoredMedia media={stored.gif} removed={removed.includes(stored.gif.id)} onToggle={() => toggleRemoved(stored.gif!.id)} />
          )}
          {gif && <PickedMedia picked={gif} onDrop={dropGif} />}
        </div>
        <input type="file" accept="image/gif" aria-label="Elegir GIF" onChange={chooseGif} />
      </fieldset>
      <FieldError messages={errors.gif} />

      <FieldError messages={errors.form} />
      <div className="actions">
        <button type="submit" disabled={busy}>{busy ? 'Guardando…' : 'Guardar'}</button>
        <Link to={id ? `/ejercicios/${id}` : `/${lastSearch}`}>Cancelar</Link>
      </div>
    </form>
  )
}
