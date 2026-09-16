import { createContext, useContext } from 'react'
import type { Credenciales, EstadoSesion, Sesion } from '../types/auth.types'

export interface AuthContextValue {
  sesion: Sesion | null
  estado: EstadoSesion
  /** Solo para decidir qué mostrar: la API vuelve a verificar el rol en cada solicitud. */
  esAdmin: boolean
  error: unknown
  reintentar: () => void
  login: (credenciales: Credenciales) => Promise<Sesion>
  logout: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth debe usarse dentro de AuthProvider')
  return context
}
