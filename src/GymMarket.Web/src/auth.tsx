import { createContext, useCallback, useContext, useEffect, useState } from 'react'
import { me } from './api.ts'

export interface AdminSession {
  userName: string | null
  refresh(): void
}

export const AdminContext = createContext<AdminSession>({ userName: null, refresh: () => {} })

export const useAdmin = () => useContext(AdminContext)

// Feeds AdminContext.Provider at the root; a file with no components keeps fast refresh working.
export function useAdminSession(): AdminSession {
  const [userName, setUserName] = useState<string | null>(null)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    let current = true
    me()
      .then(name => current && setUserName(name))
      .catch(() => current && setUserName(null))
    return () => {
      current = false
    }
  }, [version])

  const refresh = useCallback(() => setVersion(v => v + 1), [])
  return { userName, refresh }
}
