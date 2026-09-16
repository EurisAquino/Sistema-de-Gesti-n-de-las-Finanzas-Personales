import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { AlcanceCatalogo, AutoriaCatalogo } from '@/features/catalogos/api'
import { http } from '@/shared/api/httpClient'

export interface Egreso {
  id: number
  tipoEgresoId: number
  tipoEgreso: string
  renglonEgresoId: number
  renglonEgreso: string
  tipoPagoDefectoId: number
  tipoPagoDefecto: string
  descripcion: string
  activo: boolean
  autoria: AutoriaCatalogo
}

export type GuardarEgreso = Pick<Egreso, 'tipoEgresoId' | 'renglonEgresoId' | 'tipoPagoDefectoId' | 'descripcion'>

export type FiltroEgresos = {
  buscar?: string
  activo?: boolean
  tipoEgresoId?: number
  renglonEgresoId?: number
  alcance?: AlcanceCatalogo
  propietarioUsuarioId?: number
}

export const egresoKeys = {
  all: ['egresos'] as const,
  list: (filtro: FiltroEgresos) => ['egresos', filtro] as const,
}

export const egresosQuery = (filtro: FiltroEgresos = {}) =>
  queryOptions({ queryKey: egresoKeys.list(filtro), queryFn: () => http.get<Egreso[]>('/catalogos/egresos', filtro) })

export const useEgresos = () => useQuery({ ...egresosQuery(), staleTime: 60_000 })

export function useGuardarEgreso() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...datos }: GuardarEgreso & { id?: number }) =>
      id ? http.put<Egreso>(`/catalogos/egresos/${id}`, datos) : http.post<Egreso>('/catalogos/egresos', datos),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: egresoKeys.all }),
  })
}

export function useCambiarEstadoEgreso() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) => http.patch(`/catalogos/egresos/${id}/estado`, { activo }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: egresoKeys.all }),
  })
}
