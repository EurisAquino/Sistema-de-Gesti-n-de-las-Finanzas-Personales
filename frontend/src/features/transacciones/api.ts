import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { http } from '@/shared/api/httpClient'

export type TipoTransaccion = 'Ingreso' | 'Egreso'
export type EstadoTransaccion = 'Activa' | 'Anulada'
export type NivelLimite = 'SinLimite' | 'Normal' | 'Alerta' | 'Excedido'
export type OrdenTransacciones = 'Fecha' | 'Monto' | 'Numero'

export interface Transaccion {
  id: number
  tipo: TipoTransaccion
  usuarioId: number
  usuario: string
  conceptoId: number
  concepto: string
  tipoConceptoId: number | null
  tipoConcepto: string | null
  renglonEgresoId: number | null
  renglonEgreso: string | null
  tipoPagoId: number
  tipoPago: string
  fechaTransaccion: string
  fechaRegistro: string
  monto: number
  numeroTarjeta: string | null
  comentario: string | null
  estado: EstadoTransaccion
}

export interface EstadoLimiteEgresos {
  limite: number
  totalEgresos: number
  disponible: number
  porcentajeUtilizado: number
  nivel: NivelLimite
  periodoDesde: string
  periodoHasta: string
}

export interface RegistrarTransaccion {
  tipo: TipoTransaccion
  usuarioId: number
  conceptoId: number
  tipoPagoId: number
  fechaTransaccion: string
  monto: number
  numeroTarjeta: string | null
  comentario: string | null
}

export interface TransaccionRegistrada {
  transaccion: Transaccion
  estadoLimite: EstadoLimiteEgresos | null
}

export type FiltroTransacciones = {
  usuarioId?: number
  tipo?: TipoTransaccion
  desde?: string
  hasta?: string
  conceptoId?: number
  tipoConceptoId?: number
  renglonEgresoId?: number
  tipoPagoId?: number
  estado?: EstadoTransaccion
  montoMinimo?: number
  montoMaximo?: number
  buscar?: string
  ordenarPor?: OrdenTransacciones
  descendente?: boolean
  pagina?: number
  tamanoPagina?: number
}

export interface ConsultaTransacciones {
  items: Transaccion[]
  pagina: number
  tamanoPagina: number
  totalRegistros: number
  totalPaginas: number
  totalIngresos: number
  totalEgresos: number
}

export interface ResumenMensual {
  anio: number
  mes: number
  ingresos: number
  egresos: number
}

export interface ResumenCategoria {
  id: number
  descripcion: string
  total: number
}

export interface ResumenTransacciones {
  desde: string
  hasta: string
  totalIngresos: number
  totalEgresos: number
  balance: number
  cantidadTransacciones: number
  porMes: ResumenMensual[]
  egresosPorRenglon: ResumenCategoria[]
  ingresosPorTipo: ResumenCategoria[]
}

export const transaccionKeys = {
  all: ['transacciones'] as const,
  consulta: (filtro: FiltroTransacciones) => ['transacciones', 'consulta', filtro] as const,
  resumen: (usuarioId?: number) => ['transacciones', 'resumen', usuarioId] as const,
  limite: (usuarioId: number, fecha?: string) => ['transacciones', 'limite', usuarioId, fecha] as const,
}

export const consultaTransaccionesQuery = (filtro: FiltroTransacciones) =>
  queryOptions({
    queryKey: transaccionKeys.consulta(filtro),
    queryFn: () => http.get<ConsultaTransacciones>('/transacciones', filtro),
    placeholderData: keepPreviousData,
  })

export const resumenTransaccionesQuery = (usuarioId?: number) =>
  queryOptions({
    queryKey: transaccionKeys.resumen(usuarioId),
    queryFn: () => http.get<ResumenTransacciones>('/transacciones/resumen', { usuarioId }),
  })

export const limiteEgresosQuery = (usuarioId: number, fecha?: string) =>
  queryOptions({
    queryKey: transaccionKeys.limite(usuarioId, fecha),
    queryFn: () => http.get<EstadoLimiteEgresos>('/transacciones/limite-egresos', { usuarioId, fecha }),
  })

/** Recorre todas las páginas de la consulta (para exportar). */
export async function obtenerTodasLasTransacciones(filtro: FiltroTransacciones): Promise<Transaccion[]> {
  const items: Transaccion[] = []
  for (let pagina = 1; ; pagina++) {
    const respuesta = await http.get<ConsultaTransacciones>('/transacciones', { ...filtro, pagina, tamanoPagina: 100 })
    items.push(...respuesta.items)
    if (pagina >= respuesta.totalPaginas) return items
  }
}

export function useRegistrarTransaccion() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (datos: RegistrarTransaccion) => http.post<TransaccionRegistrada>('/transacciones', datos),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: transaccionKeys.all }),
  })
}

export function useAnularTransaccion() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => http.patch(`/transacciones/${id}/anular`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: transaccionKeys.all }),
  })
}
