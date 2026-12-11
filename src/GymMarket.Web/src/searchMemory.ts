// Query string of the last search shown ("?q=…" or ""), so leaving an exercise returns to the same results.
export let lastSearch = ''

export function rememberSearch(search: string) {
  lastSearch = search
}
