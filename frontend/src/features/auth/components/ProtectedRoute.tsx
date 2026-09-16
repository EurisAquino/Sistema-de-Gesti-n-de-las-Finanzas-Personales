import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '../hooks/useAuth'
import { ErrorDeSesion, PantallaCargaSesion } from './SessionStatus'

/**
 * Exige una sesión para renderizar las rutas hijas. Es solo experiencia de usuario:
 * la API rechaza con 401 cualquier solicitud sin sesión aunque se omita esta guarda.
 */
export function ProtectedRoute() {
  const { estado, error, reintentar } = useAuth()
  const location = useLocation()

  if (estado === 'cargando') return <PantallaCargaSesion />
  if (estado === 'error') return <ErrorDeSesion error={error} onRetry={reintentar} />
  if (estado === 'anonimo') return <Navigate to="/login" replace state={{ from: `${location.pathname}${location.search}` }} />

  return <Outlet />
}
