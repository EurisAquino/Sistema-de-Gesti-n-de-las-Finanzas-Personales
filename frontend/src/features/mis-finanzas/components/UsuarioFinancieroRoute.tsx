import { Navigate, Outlet, useLocation } from 'react-router'
import { PantallaCargaSesion } from '@/features/auth/components/SessionStatus'
import { useMisUsuariosFinancieros } from '../api/misFinanzas.api'

/**
 * Si la cuenta tiene varios usuarios financieros vinculados y la sesión aún no eligió uno, envía a la pantalla de selección.
 * Es solo experiencia de usuario: la API responde 409 (usuarios.seleccion_requerida) a los datos propios hasta que se elija.
 */
export function UsuarioFinancieroRoute() {
  const { data, isPending } = useMisUsuariosFinancieros()
  const location = useLocation()

  if (isPending) return <PantallaCargaSesion />
  if (data?.seleccionRequerida) return <Navigate to="/seleccionar-usuario" replace state={{ from: `${location.pathname}${location.search}` }} />

  return <Outlet />
}
