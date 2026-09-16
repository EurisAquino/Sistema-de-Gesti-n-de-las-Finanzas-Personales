import { useCallback, useEffect, useMemo, type ReactNode } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { onSesionExpirada } from '@/shared/api/httpClient'
import { authKeys, cerrarSesion, iniciarSesion, obtenerSesion } from '../api/auth.api'
import { AuthContext, type AuthContextValue } from '../hooks/useAuth'
import { esAdmin } from '../session'
import type { Credenciales, EstadoSesion, Sesion } from '../types/auth.types'

/** Mantiene la sesión obtenida de GET /api/auth/me y expone login y logout. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const consulta = useQuery({ queryKey: authKeys.sesion, queryFn: obtenerSesion, staleTime: 5 * 60_000 })

  /** Cambia la sesión y descarta los datos cacheados de la identidad anterior. */
  const reemplazarSesion = useCallback(
    (sesion: Sesion | null) => {
      queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== authKeys.sesion[0] })
      queryClient.setQueryData(authKeys.sesion, sesion)
    },
    [queryClient],
  )

  useEffect(() => {
    onSesionExpirada(() => reemplazarSesion(null))
    return () => onSesionExpirada(null)
  }, [reemplazarSesion])

  const login = useCallback(
    async (credenciales: Credenciales) => {
      const sesion = await iniciarSesion(credenciales)
      reemplazarSesion(sesion)
      return sesion
    },
    [reemplazarSesion],
  )

  const logout = useCallback(async () => {
    try {
      await cerrarSesion()
    } finally {
      reemplazarSesion(null)
    }
  }, [reemplazarSesion])

  const sesion = consulta.data ?? null
  const estado: EstadoSesion = sesion ? 'autenticado' : consulta.isPending ? 'cargando' : consulta.isError ? 'error' : 'anonimo'
  const { error, refetch } = consulta

  const value = useMemo<AuthContextValue>(
    () => ({ sesion, estado, esAdmin: esAdmin(sesion), error, reintentar: () => void refetch(), login, logout }),
    [sesion, estado, error, refetch, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
