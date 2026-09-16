import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { http } from '@/shared/api/httpClient'

export interface Corte {
  id: number
  usuarioId: number
  usuario: string
  anio: number
  mes: number
  fechaDesde: string
  fechaCorte: string
  balanceInicial: number
  totalIngresos: number
  totalEgresos: number
  balanceAlCorte: number
  fechaProceso: string
  /** Cuenta que procesó el corte: el titular o un administrador. */
  procesadoPorCuentaId: string | null
  procesadoPor: string | null
}

export interface ProximoCorte {
  usuarioId: number
  anio: number
  mes: number
  fechaDesde: string
  fechaCorte: string
  disponible: boolean
}

export interface ReporteCortes {
  cortes: Corte[]
  cantidadCortes: number
  totalIngresos: number
  totalEgresos: number
  resultadoNeto: number
}

export interface LoteCortes {
  anio: number
  mes: number
  procesados: Corte[]
  omitidos: { usuarioId: number; usuario: string; motivo: string }[]
}

export type PeriodoCorte = { usuarioId: number; anio: number; mes: number }
export type FiltroReporteCortes = { usuarioId?: number; desde?: string; hasta?: string }

export const corteKeys = {
  all: ['cortes'] as const,
  reporte: (filtro: FiltroReporteCortes) => ['cortes', 'reporte', filtro] as const,
  proximo: (usuarioId: number) => ['cortes', 'proximo', usuarioId] as const,
  simulacion: (periodo: PeriodoCorte) => ['cortes', 'simulacion', periodo] as const,
}

export const reporteCortesQuery = (filtro: FiltroReporteCortes) =>
  queryOptions({ queryKey: corteKeys.reporte(filtro), queryFn: () => http.get<ReporteCortes>('/cortes', filtro) })

export const proximoCorteQuery = (usuarioId: number) =>
  queryOptions({ queryKey: corteKeys.proximo(usuarioId), queryFn: () => http.get<ProximoCorte>('/cortes/proximo', { usuarioId }) })

export const simulacionCorteQuery = (periodo: PeriodoCorte) =>
  queryOptions({ queryKey: corteKeys.simulacion(periodo), queryFn: () => http.get<Corte>('/cortes/simulacion', periodo), retry: false })

function useInvalidarCortes() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: corteKeys.all })
}

export function useProcesarCorte() {
  const invalidar = useInvalidarCortes()
  return useMutation({ mutationFn: (periodo: PeriodoCorte) => http.post<Corte>('/cortes', periodo), onSuccess: invalidar })
}

export function useProcesarLoteCortes() {
  const invalidar = useInvalidarCortes()
  return useMutation({ mutationFn: (periodo: { anio: number; mes: number }) => http.post<LoteCortes>('/cortes/lote', periodo), onSuccess: invalidar })
}

export function useRevertirCorte() {
  const invalidar = useInvalidarCortes()
  return useMutation({ mutationFn: (id: number) => http.delete(`/cortes/${id}`), onSuccess: invalidar })
}
