import type { ExerciseDetail, ExerciseListItem, LookupItem, PagedResult } from './types.ts'

async function getJson<T>(url: string): Promise<T> {
  const response = await fetch(url)
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.json() as Promise<T>
}

export function searchExercises(params: { q?: string; muscleId?: number; equipmentId?: number; page?: number }) {
  const query = new URLSearchParams()
  if (params.q) query.set('q', params.q)
  if (params.muscleId) query.set('muscleId', String(params.muscleId))
  if (params.equipmentId) query.set('equipmentId', String(params.equipmentId))
  if (params.page && params.page > 1) query.set('page', String(params.page))
  return getJson<PagedResult<ExerciseListItem>>(`/api/exercises?${query}`)
}

export async function getExercise(id: number): Promise<ExerciseDetail | null> {
  const response = await fetch(`/api/exercises/${id}`)
  if (response.status === 404) return null
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.json() as Promise<ExerciseDetail>
}

export const getMuscles = () => getJson<LookupItem[]>('/api/muscles')

export const getEquipment = () => getJson<LookupItem[]>('/api/equipment')

export const mediaUrl = (id: number) => `/api/media/${id}`

export async function login(userName: string, password: string): Promise<boolean> {
  const response = await fetch('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ userName, password }),
  })
  if (response.status === 401) return false
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return true
}

export async function logout() {
  await fetch('/api/auth/logout', { method: 'POST' })
}

export async function me(): Promise<string | null> {
  const response = await fetch('/api/auth/me')
  if (response.status === 401) return null
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return ((await response.json()) as { userName: string }).userName
}

export type SaveResult = { ok: true; exercise: ExerciseDetail } | { ok: false; errors: Record<string, string[]> }

// Errors that belong to no field come back under the "form" key.
export async function saveExercise(form: FormData, id?: number): Promise<SaveResult> {
  const response = await fetch(id ? `/api/exercises/${id}` : '/api/exercises', { method: id ? 'PUT' : 'POST', body: form })
  if (response.ok) return { ok: true, exercise: (await response.json()) as ExerciseDetail }
  if (response.status === 400) return { ok: false, errors: ((await response.json()) as { errors: Record<string, string[]> }).errors }
  if (response.status === 401) return { ok: false, errors: { form: ['Tu sesión ha caducado. Vuelve a entrar.'] } }
  if (response.status === 404) return { ok: false, errors: { form: ['Este ejercicio ya no existe.'] } }
  throw new Error(`HTTP ${response.status}`)
}

export async function deleteExercise(id: number) {
  const response = await fetch(`/api/exercises/${id}`, { method: 'DELETE' })
  if (!response.ok && response.status !== 404) throw new Error(`HTTP ${response.status}`)
}
