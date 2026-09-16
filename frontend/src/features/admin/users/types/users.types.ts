import type { Rol } from '@/features/auth/types/auth.types'

/** Cuenta de acceso tal como la devuelve la API (sin hash, security stamp ni tokens). */
export interface Cuenta {
  id: string
  userName: string
  email: string
  firstName: string
  lastName: string
  phone: string | null
  role: Rol
  isActive: boolean
  isLockedOut: boolean
  createdAt: string
  updatedAt: string
}

/* Cada operación envía únicamente sus campos: la API rechaza propiedades adicionales. */

export interface CrearCuenta {
  firstName: string
  lastName: string
  email: string
  userName: string
  password: string
  role: Rol
  phone: string | null
}

export interface EditarPerfil {
  firstName: string
  lastName: string
  phone: string | null
}

export interface EditarCredenciales {
  email: string
  userName: string
}

export interface FiltroCuentas {
  search?: string
  isActive?: boolean
  role?: Rol
}
