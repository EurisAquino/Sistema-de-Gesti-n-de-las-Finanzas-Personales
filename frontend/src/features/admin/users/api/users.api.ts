import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { authKeys } from '@/features/auth/api/auth.api'
import type { Rol } from '@/features/auth/types/auth.types'
import { http } from '@/shared/api/httpClient'
import type { CrearCuenta, Cuenta, EditarCredenciales, EditarPerfil, FiltroCuentas } from '../types/users.types'

const BASE = '/admin/users'

export const cuentaKeys = {
  all: ['admin-users'] as const,
  list: (filtro: FiltroCuentas) => ['admin-users', 'list', filtro] as const,
  detail: (id: string) => ['admin-users', 'detail', id] as const,
}

export const cuentasQuery = (filtro: FiltroCuentas = {}) =>
  queryOptions({ queryKey: cuentaKeys.list(filtro), queryFn: () => http.get<Cuenta[]>(BASE, { ...filtro }) })

export const cuentaQuery = (id: string) => queryOptions({ queryKey: cuentaKeys.detail(id), queryFn: () => http.get<Cuenta>(`${BASE}/${id}`) })

/**
 * Tras cualquier cambio se refrescan las cuentas y también la sesión: si el administrador modificó su propia
 * cuenta (rol, credenciales), la API pudo revocar su sesión y la interfaz debe reflejarlo.
 */
function useMutacionDeCuentas<TVariables, TResultado>(mutationFn: (variables: TVariables) => Promise<TResultado>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn,
    onSuccess: () =>
      Promise.all([queryClient.invalidateQueries({ queryKey: cuentaKeys.all }), queryClient.invalidateQueries({ queryKey: authKeys.sesion })]),
  })
}

export const useCrearCuenta = () => useMutacionDeCuentas((datos: CrearCuenta) => http.post<Cuenta>(BASE, datos))

export const useEditarPerfil = () =>
  useMutacionDeCuentas(({ id, datos }: { id: string; datos: EditarPerfil }) => http.put<Cuenta>(`${BASE}/${id}`, datos))

export const useEditarCredenciales = () =>
  useMutacionDeCuentas(({ id, datos }: { id: string; datos: EditarCredenciales }) => http.patch<Cuenta>(`${BASE}/${id}/credentials`, datos))

export const useCambiarRol = () => useMutacionDeCuentas(({ id, role }: { id: string; role: Rol }) => http.patch<Cuenta>(`${BASE}/${id}/role`, { role }))

export const useResetearPassword = () =>
  useMutacionDeCuentas(({ id, newPassword }: { id: string; newPassword: string }) => http.post<void>(`${BASE}/${id}/reset-password`, { newPassword }))

export const useCambiarEstadoCuenta = () =>
  useMutacionDeCuentas(({ id, activo }: { id: string; activo: boolean }) => http.patch(`${BASE}/${id}/${activo ? 'activate' : 'deactivate'}`))

export const useEliminarCuenta = () => useMutacionDeCuentas((id: string) => http.delete(`${BASE}/${id}`))

export const etiquetaRol: Record<Rol, string> = { Admin: 'Administrador', User: 'Usuario' }
