import type { Sesion } from './types/auth.types'

export const esAdmin = (sesion: Sesion | null | undefined): boolean => sesion?.roles.includes('Admin') ?? false

export const RUTA_INICIAL_USUARIO = '/mi-resumen'

/**
 * Ruta a la que ir tras iniciar sesión: por defecto "Mi resumen" para cualquier rol, salvo que se pidiera otra pantalla concreta.
 * La raíz ("/") no cuenta como pantalla concreta. Solo acepta rutas internas para evitar redirecciones abiertas
 * (p. ej. "//sitio-externo" o "/\sitio-externo", que el navegador interpreta como otro dominio).
 */
export function rutaDeRetorno(from: unknown): string {
  const esInterna =
    typeof from === 'string' && from.startsWith('/') && !from.startsWith('//') && !from.startsWith('/\\') && !from.startsWith('/login')
  return esInterna && from !== '/' ? from : RUTA_INICIAL_USUARIO
}

export const nombreCompleto = (persona: { firstName: string; lastName: string }): string => `${persona.firstName} ${persona.lastName}`.trim()
