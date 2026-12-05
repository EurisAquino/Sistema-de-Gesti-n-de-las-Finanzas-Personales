import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { authKeys } from '@/features/auth/api/auth.api'
import type { Corte, FiltroReporteCortes, ProximoCorte, ReporteCortes } from '@/features/cortes/api'
import type {
  ActualizarTransaccion,
  ConsultaTransacciones,
  EstadoLimiteEgresos,
  FiltroTransacciones,
  RegistrarTransaccion,
  ResumenTransacciones,
  TransaccionActualizada,
  TransaccionRegistrada,
} from '@/features/transacciones/api'
import type { Usuario } from '@/features/usuarios/api'
import { ApiError, http } from '@/shared/api/httpClient'

/*
 * Ninguna operación envía usuarioId: la API resuelve el usuario financiero a partir de la sesión,
 * rechaza el campo en el cuerpo de las solicitudes y responde 404 ante recursos de otros usuarios.
 */
export type FiltroMisTransacciones = Omit<FiltroTransacciones, 'usuarioId'>
export type RegistrarMiTransaccion = Omit<RegistrarTransaccion, 'usuarioId'>
export type FiltroMisCortes = Omit<FiltroReporteCortes, 'usuarioId'>
export type PeriodoMiCorte = { anio: number; mes: number }

/** Usuarios financieros vinculados a la cuenta de la sesión y con cuál opera. */
export interface MisUsuariosFinancieros {
  usuarios: Usuario[]
  usuarioActivoId: number | null
  /** La cuenta tiene varios usuarios y aún no eligió uno: sus datos no están disponibles hasta elegir. */
  seleccionRequerida: boolean
}

export const misFinanzasKeys = {
  all: ['mis-finanzas'] as const,
  usuario: ['mis-finanzas', 'usuario'] as const,
  usuarios: ['mis-finanzas', 'usuarios'] as const,
  transacciones: (filtro: FiltroMisTransacciones) => ['mis-finanzas', 'transacciones', filtro] as const,
  resumen: ['mis-finanzas', 'resumen'] as const,
  limite: (fecha?: string) => ['mis-finanzas', 'limite', fecha] as const,
  cortes: (filtro: FiltroMisCortes) => ['mis-finanzas', 'cortes', filtro] as const,
  proximoCorte: ['mis-finanzas', 'proximo-corte'] as const,
  simulacionCorte: (periodo: PeriodoMiCorte) => ['mis-finanzas', 'simulacion-corte', periodo] as const,
}

export const esCuentaSinVincular = (error: unknown) => error instanceof ApiError && error.code === 'usuarios.cuenta_sin_vincular'

export const obtenerMiLimiteEgresos = (fecha?: string) => http.get<EstadoLimiteEgresos>('/me/transacciones/limite-egresos', { fecha })

export const useMiUsuarioFinanciero = () =>
  useQuery({ queryKey: misFinanzasKeys.usuario, queryFn: () => http.get<Usuario>('/me/usuario-financiero') })

export const useMisUsuariosFinancieros = () =>
  useQuery({ queryKey: misFinanzasKeys.usuarios, queryFn: () => http.get<MisUsuariosFinancieros>('/me/usuarios-financieros'), staleTime: 5 * 60_000 })

/** Elige el usuario financiero con el que opera la sesión. La API solo acepta usuarios vinculados a la cuenta. */
export function useSeleccionarUsuarioFinanciero() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (usuarioId: number) => http.post<Usuario>('/me/usuario-financiero', { usuarioId }),
    // Los datos cacheados (transacciones, cortes, catálogos personales) eran del usuario anterior: se descartan todos salvo la sesión.
    onSuccess: () => queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== authKeys.sesion[0] }),
  })
}

export const useMisTransacciones = (filtro: FiltroMisTransacciones) =>
  useQuery({
    queryKey: misFinanzasKeys.transacciones(filtro),
    queryFn: () => http.get<ConsultaTransacciones>('/me/transacciones', filtro),
    placeholderData: keepPreviousData,
  })

export const useMiResumen = () =>
  useQuery({ queryKey: misFinanzasKeys.resumen, queryFn: () => http.get<ResumenTransacciones>('/me/transacciones/resumen') })

export const useMiLimiteEgresos = () => useQuery({ queryKey: misFinanzasKeys.limite(), queryFn: () => obtenerMiLimiteEgresos() })

export const useMisCortes = (filtro: FiltroMisCortes) =>
  useQuery({
    queryKey: misFinanzasKeys.cortes(filtro),
    queryFn: () => http.get<ReporteCortes>('/me/cortes', filtro),
    placeholderData: keepPreviousData,
  })

export const useMiProximoCorte = () =>
  useQuery({ queryKey: misFinanzasKeys.proximoCorte, queryFn: () => http.get<ProximoCorte>('/me/cortes/proximo') })

export const useMiSimulacionCorte = (periodo: PeriodoMiCorte, enabled: boolean) =>
  useQuery({
    queryKey: misFinanzasKeys.simulacionCorte(periodo),
    queryFn: () => http.get<Corte>('/me/cortes/simulacion', periodo),
    retry: false,
    enabled,
  })

function useInvalidarMisFinanzas() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: misFinanzasKeys.all })
}

export function useRegistrarMiTransaccion() {
  const invalidar = useInvalidarMisFinanzas()
  return useMutation({
    mutationFn: (datos: RegistrarMiTransaccion) => http.post<TransaccionRegistrada>('/me/transacciones', datos),
    onSuccess: invalidar,
  })
}

export function useActualizarMiTransaccion() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, datos }: { id: number; datos: ActualizarTransaccion }) => http.put<TransaccionActualizada>(`/me/transacciones/${id}`, datos),
    onSuccess: () => Promise.all([queryClient.invalidateQueries({ queryKey: misFinanzasKeys.all }), queryClient.invalidateQueries({ queryKey: ['transacciones'] })]),
  })
}

export function useAnularMiTransaccion() {
  const invalidar = useInvalidarMisFinanzas()
  return useMutation({ mutationFn: (id: number) => http.patch(`/me/transacciones/${id}/anular`), onSuccess: invalidar })
}

export function useProcesarMiCorte() {
  const invalidar = useInvalidarMisFinanzas()
  return useMutation({ mutationFn: (periodo: PeriodoMiCorte) => http.post<Corte>('/me/cortes', periodo), onSuccess: invalidar })
}

export function useRevertirMiCorte() {
  const invalidar = useInvalidarMisFinanzas()
  return useMutation({ mutationFn: (id: number) => http.delete(`/me/cortes/${id}`), onSuccess: invalidar })
}
