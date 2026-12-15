import { hashKey, type QueryClient } from '@tanstack/react-query'
import { authKeys, obtenerSesion } from '@/features/auth/api/auth.api'
import type { Sesion } from '@/features/auth/types/auth.types'
import { misFinanzasKeys, type MisUsuariosFinancieros } from '@/features/mis-finanzas/api/misFinanzas.api'
import { http } from '@/shared/api/httpClient'

/**
 * - `vigente`: misma identidad y mismo usuario financiero; los datos se refrescan en segundo plano.
 * - `expirada`: la API ya no reconoce la sesión; se descartaron los datos y la app vuelve al inicio de sesión.
 * - `cambiada`: otra identidad u otro usuario financiero activo. Quien llama debe reiniciar la app para que ninguna
 *   pantalla montada conserve datos (o datos previos de una paginación) del contexto anterior.
 */
export type ResultadoRevalidacion = 'vigente' | 'expirada' | 'cambiada'

const esDeLaSesion = (clave: readonly unknown[]) => clave[0] === authKeys.sesion[0]
const HASH_USUARIOS = hashKey(misFinanzasKeys.usuarios)

/**
 * Al volver de segundo plano confirma con la API que la sesión y el usuario financiero activo siguen siendo los que
 * muestra la app, antes de volver a mostrar datos protegidos. Rechaza si no se pudo comprobar (por ejemplo, sin
 * conexión): la interfaz debe seguir cubierta.
 */
export async function revalidarSesion(queryClient: QueryClient): Promise<ResultadoRevalidacion> {
  const anterior = queryClient.getQueryData<Sesion | null>(authKeys.sesion)
  if (!anterior) return 'vigente' // Sin sesión no hay datos protegidos en pantalla.

  const sesion = await obtenerSesion()
  if (!sesion) {
    // Igual que AuthProvider al expirar la sesión: solo queda la consulta de la sesión, ahora vacía.
    queryClient.removeQueries({ predicate: (query) => !esDeLaSesion(query.queryKey) })
    queryClient.setQueryData(authKeys.sesion, null)
    return 'expirada'
  }
  if (sesion.id !== anterior.id) return 'cambiada'

  const usuariosAnteriores = queryClient.getQueryData<MisUsuariosFinancieros>(misFinanzasKeys.usuarios)
  const usuarios = await http.get<MisUsuariosFinancieros>('/me/usuarios-financieros')
  if (usuariosAnteriores && usuarios.usuarioActivoId !== usuariosAnteriores.usuarioActivoId) return 'cambiada'

  queryClient.setQueryData(authKeys.sesion, sesion)
  queryClient.setQueryData(misFinanzasKeys.usuarios, usuarios)
  // Lo demás pudo cambiar mientras la app no estaba visible: se refresca sin ocultar lo que ya se muestra.
  void queryClient.invalidateQueries({ predicate: (query) => !esDeLaSesion(query.queryKey) && query.queryHash !== HASH_USUARIOS })
  return 'vigente'
}
