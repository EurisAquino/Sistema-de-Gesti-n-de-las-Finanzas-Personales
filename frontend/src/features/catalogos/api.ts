import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { http } from '@/shared/api/httpClient'

export type AlcanceCatalogo = 'Todos' | 'Globales' | 'Personales'

/**
 * Propiedad de un registro de catálogo, según quien consulta. Los globales los ven todos y solo los modifica un
 * administrador; los personales solo los ve su usuario financiero dueño, aunque otros usuarios compartan su cuenta.
 * Los nombres de propietario y creador solo llegan al administrador.
 */
export interface AutoriaCatalogo {
  esGlobal: boolean
  editable: boolean
  propietarioCuentaId: string | null
  /** Nombre de usuario de la cuenta titular del propietario. */
  propietario: string | null
  propietarioUsuarioId: number | null
  /** Nombre del usuario financiero propietario. */
  propietarioUsuario: string | null
  creadoPorCuentaId: string | null
  creadoPor: string | null
}

export interface CatalogoSimple {
  id: number
  descripcion: string
  activo: boolean
  autoria: AutoriaCatalogo
}

export interface FiltroCatalogo {
  buscar?: string
  activo?: boolean
  alcance?: AlcanceCatalogo
  /** Solo lo aplica la API para administradores. */
  propietarioUsuarioId?: number
}

/** Rutas de los catálogos de estructura simple (identificador, descripción y estado). */
export type RutaCatalogo = 'tipos-egreso' | 'tipos-ingreso' | 'renglones-egreso' | 'tipos-pago'

const base = (ruta: RutaCatalogo) => `/catalogos/${ruta}`

export const catalogoKeys = {
  all: (ruta: RutaCatalogo) => ['catalogos', ruta] as const,
  list: (ruta: RutaCatalogo, filtro: FiltroCatalogo) => ['catalogos', ruta, filtro] as const,
}

export const catalogoQuery = (ruta: RutaCatalogo, filtro: FiltroCatalogo = {}) =>
  queryOptions({
    queryKey: catalogoKeys.list(ruta, filtro),
    queryFn: () => http.get<CatalogoSimple[]>(base(ruta), { ...filtro }),
  })

/** Catálogo completo visible para la sesión (activos e inactivos) para poblar selects y resolver descripciones. */
export const useCatalogo = (ruta: RutaCatalogo) => useQuery({ ...catalogoQuery(ruta), staleTime: 60_000 })

export function useGuardarCatalogo(ruta: RutaCatalogo) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, descripcion }: { id?: number; descripcion: string }) =>
      id ? http.put<CatalogoSimple>(`${base(ruta)}/${id}`, { descripcion }) : http.post<CatalogoSimple>(base(ruta), { descripcion }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: catalogoKeys.all(ruta) }),
  })
}

export function useCambiarEstadoCatalogo(ruta: RutaCatalogo) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) => http.patch(`${base(ruta)}/${id}/estado`, { activo }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: catalogoKeys.all(ruta) }),
  })
}

/** Opciones de un select: activos más el valor actual aunque esté inactivo, para no perderlo al editar. */
export function opcionesActivas<T extends { id: number; activo: boolean }>(items: T[] | undefined, idActual?: number): T[] {
  return (items ?? []).filter((item) => item.activo || item.id === idActual)
}

/**
 * Registros que puede usar un usuario financiero: los globales y los suyos. Con null (registro global) solo los globales.
 * La API aplica la misma regla; aquí solo evita ofrecer opciones que serían rechazadas.
 */
export const visiblePara =
  (propietarioUsuarioId: number | null | undefined) =>
  (item: { autoria: AutoriaCatalogo }): boolean =>
    item.autoria.esGlobal || (propietarioUsuarioId != null && item.autoria.propietarioUsuarioId === propietarioUsuarioId)

/** Nombre con el que se muestra al propietario de un catálogo personal (solo el administrador recibe los nombres). */
export const nombrePropietario = (autoria: AutoriaCatalogo): string | null =>
  autoria.propietarioUsuario ?? (autoria.propietario ? `@${autoria.propietario}` : null)
