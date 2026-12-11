export type Level = 'Beginner' | 'Intermediate' | 'Advanced'

export const levelLabels: Record<Level, string> = {
  Beginner: 'Principiante',
  Intermediate: 'Intermedio',
  Advanced: 'Avanzado',
}

export interface LookupItem {
  id: number
  name: string
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface ExerciseListItem {
  id: number
  name: string
  mainMuscle: string | null
  equipment: string
  level: Level | null
  language: 'es' | 'en'
  thumbnailId: number | null
}

export interface MediaInfo {
  id: number
  license: string | null
  licenseAuthor: string | null
  sourceUrl: string | null
}

export interface ProvenanceInfo {
  source: 'Manual' | 'Wger'
  sourceUrl: string | null
  license: string | null
  licenseAuthor: string | null
}

export interface ExerciseDetail {
  id: number
  name: string
  description: string | null
  language: 'es' | 'en'
  mainMuscle: LookupItem | null
  secondaryMuscles: LookupItem[]
  equipment: LookupItem
  level: Level | null
  photos: MediaInfo[]
  gif: MediaInfo | null
  thumbnailId: number | null
  provenance: ProvenanceInfo
}
