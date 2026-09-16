import { ShieldAlert } from 'lucide-react'
import { Link, Navigate, Outlet, useLocation } from 'react-router'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { EmptyState } from '@/shared/ui/Feedback'
import { useAuth } from '../hooks/useAuth'
import { RUTA_INICIAL_USUARIO } from '../session'

/**
 * Oculta las secciones administrativas a quien no es administrador. Es solo experiencia de usuario:
 * la API responde 403 a un usuario sin rol Admin aunque fuerce la URL o llame al endpoint directamente.
 */
export function AdminRoute() {
  const { esAdmin } = useAuth()
  const location = useLocation()

  if (esAdmin) return <Outlet />
  if (location.pathname === '/') return <Navigate to={RUTA_INICIAL_USUARIO} replace />

  return <AccesoDenegado />
}

export function AccesoDenegado() {
  return (
    <Card className="mx-auto mt-10 max-w-lg">
      <EmptyState
        icon={<ShieldAlert className="size-6" />}
        title="Acceso denegado"
        description="Su cuenta no tiene permisos para ver esta sección."
        action={
          <Link to="/profile">
            <Button>Ir a mi perfil</Button>
          </Link>
        }
      />
    </Card>
  )
}
