import type { ExerciseListItem, PagedResult } from './types.ts'

// Query string of the last search shown ("?q=…" or ""), so leaving an exercise returns to the same results.
export let lastSearch = ''

export function rememberSearch(search: string) {
  lastSearch = search
}

// The last results and how far down the list was, so coming back shows the same place at once instead of loading again from the top.
export let lastResults: { key: string; result: PagedResult<ExerciseListItem> } | undefined
export let lastScrollY = 0

export function rememberResults(key: string, result: PagedResult<ExerciseListItem>) {
  lastResults = { key, result }
}

export function rememberScroll(y: number) {
  lastScrollY = y
}
