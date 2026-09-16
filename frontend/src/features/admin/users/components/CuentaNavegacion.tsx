import { ArrowLeft, UserX } from 'lucide-react'
import { Link } from 'react-router'
import { ApiError, mensajeDeError } from '@/shared/api/httpClient'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { EmptyState } from '@/shared/ui/Feedback'

export function VolverA({ to, children }: { to: string; children: string }) {
  return (
    <Link to={to} className="mb-3 inline-flex items-center gap-1.5 text-sm text-fg-muted hover:text-fg">
      <ArrowLeft className="size-4" aria-hidden />
      {children}
    </Link>
  )
}

export function CuentaNoDisponible({ error }: { error: unknown }) {
  const noExiste = error instanceof ApiError && error.status === 404
  return (
    <Card className="mx-auto mt-10 max-w-lg">
      <EmptyState
        icon={<UserX className="size-6" />}
        title={noExiste ? 'Cuenta no encontrada' : 'No se pudo cargar la cuenta'}
        description={noExiste ? 'La cuenta no existe o fue eliminada.' : mensajeDeError(error)}
        action={
          <Link to="/admin/users">
            <Button>Volver a las cuentas</Button>
          </Link>
        }
      />
    </Card>
  )
}
