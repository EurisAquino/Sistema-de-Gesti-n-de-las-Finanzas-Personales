import { useQuery } from '@tanstack/react-query'
import type { Rol } from '@/features/auth/types/auth.types'
import { http } from '@/shared/api/httpClient'

export interface MiPerfil {
  id: string
  userName: string
  email: string
  firstName: string
  lastName: string
  phone: string | null
  roles: Rol[]
  createdAt: string
  updatedAt: string
}

export const perfilKeys = {
  propio: ['perfil', 'propio'] as const,
}

/** El perfil siempre corresponde a la sesión: la solicitud no envía ningún identificador. */
export const useMiPerfil = () => useQuery({ queryKey: perfilKeys.propio, queryFn: () => http.get<MiPerfil>('/me/profile') })
