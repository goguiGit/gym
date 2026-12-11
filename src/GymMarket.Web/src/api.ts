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
