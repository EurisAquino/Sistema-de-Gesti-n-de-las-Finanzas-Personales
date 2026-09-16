import { ApiError, http } from '@/shared/api/httpClient'
import type { Credenciales, Sesion } from '../types/auth.types'

export const authKeys = {
  sesion: ['auth', 'sesion'] as const,
}

/** Devuelve la sesión actual o null si no hay una sesión válida (401). */
export async function obtenerSesion(): Promise<Sesion | null> {
  try {
    return await http.get<Sesion>('/auth/me')
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) return null
    throw error
  }
}

export const iniciarSesion = (credenciales: Credenciales) => http.post<Sesion>('/auth/login', credenciales)

export const cerrarSesion = () => http.post<void>('/auth/logout')
