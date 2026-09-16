export type Rol = 'Admin' | 'User'

/** Sesión devuelta por GET /api/auth/me. Sirve para navegar y presentar; la autorización real la aplica la API. */
export interface Sesion {
  id: string
  userName: string
  email: string
  firstName: string
  lastName: string
  roles: Rol[]
}

export interface Credenciales {
  userNameOrEmail: string
  password: string
}

export type EstadoSesion = 'cargando' | 'autenticado' | 'anonimo' | 'error'
