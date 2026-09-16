import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { AlcanceCatalogo, AutoriaCatalogo } from '@/features/catalogos/api'
import { http } from '@/shared/api/httpClient'

export interface Ingreso {
  id: number
  tipoIngresoId: number
  tipoIngreso: string
  descripcion: string
  institucion: string
  activo: boolean
  autoria: AutoriaCatalogo
}

export type GuardarIngreso = Pick<Ingreso, 'tipoIngresoId' | 'descripcion' | 'institucion'>

export type FiltroIngresos = { buscar?: string; activo?: boolean; tipoIngresoId?: number; alcance?: AlcanceCatalogo; propietarioUsuarioId?: number }

export const ingresoKeys = {
  all: ['ingresos'] as const,
  list: (filtro: FiltroIngresos) => ['ingresos', filtro] as const,
}

export const ingresosQuery = (filtro: FiltroIngresos = {}) =>
  queryOptions({ queryKey: ingresoKeys.list(filtro), queryFn: () => http.get<Ingreso[]>('/catalogos/ingresos', filtro) })

export const useIngresos = () => useQuery({ ...ingresosQuery(), staleTime: 60_000 })

export function useGuardarIngreso() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...datos }: GuardarIngreso & { id?: number }) =>
      id ? http.put<Ingreso>(`/catalogos/ingresos/${id}`, datos) : http.post<Ingreso>('/catalogos/ingresos', datos),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ingresoKeys.all }),
  })
}

export function useCambiarEstadoIngreso() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) => http.patch(`/catalogos/ingresos/${id}/estado`, { activo }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ingresoKeys.all }),
  })
}
