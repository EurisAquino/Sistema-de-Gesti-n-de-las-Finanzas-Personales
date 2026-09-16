import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { http } from '@/shared/api/httpClient'

export type TipoPersona = 'Fisica' | 'Juridica'

export interface Usuario {
  id: number
  nombre: string
  cedula: string
  tipoPersona: TipoPersona
  limiteEgresos: number
  diaCorte: number
  activo: boolean
  /** Cuenta de acceso titular: puede consultar estos datos desde "Mis finanzas". */
  cuentaId: string | null
}

export type GuardarUsuario = Omit<Usuario, 'id' | 'activo' | 'cuentaId'>

export interface FiltroUsuarios {
  buscar?: string
  activo?: boolean
  tipoPersona?: TipoPersona
}

export const usuarioKeys = {
  all: ['usuarios'] as const,
  list: (filtro: FiltroUsuarios) => ['usuarios', filtro] as const,
}

export const usuariosQuery = (filtro: FiltroUsuarios = {}) =>
  queryOptions({ queryKey: usuarioKeys.list(filtro), queryFn: () => http.get<Usuario[]>('/usuarios', { ...filtro }) })

export const useUsuarios = (enabled = true) => useQuery({ ...usuariosQuery(), staleTime: 60_000, enabled })

export function useGuardarUsuario() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...datos }: GuardarUsuario & { id?: number }) =>
      id ? http.put<Usuario>(`/usuarios/${id}`, datos) : http.post<Usuario>('/usuarios', datos),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: usuarioKeys.all }),
  })
}

export function useCambiarEstadoUsuario() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) => http.patch(`/usuarios/${id}/estado`, { activo }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: usuarioKeys.all }),
  })
}

/** Vincula (o con null, desvincula) la cuenta de acceso titular del usuario financiero. */
export function useVincularCuenta() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, cuentaId }: { id: number; cuentaId: string | null }) => http.patch<Usuario>(`/usuarios/${id}/cuenta`, { cuentaId }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: usuarioKeys.all }),
  })
}

export const etiquetaTipoPersona: Record<TipoPersona, string> = { Fisica: 'Física', Juridica: 'Jurídica' }
