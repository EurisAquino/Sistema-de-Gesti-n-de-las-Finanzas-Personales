import { Check, ChevronRight, Loader2, LogOut } from 'lucide-react'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { ErrorDeSesion, PantallaCargaSesion } from '@/features/auth/components/SessionStatus'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { rutaDeRetorno } from '@/features/auth/session'
import { mensajeDeError } from '@/shared/api/httpClient'
import { formatDocumento, iniciales } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/Badge'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { Alert } from '@/shared/ui/Feedback'
import { useMisUsuariosFinancieros, useSeleccionarUsuarioFinanciero } from '../api/misFinanzas.api'

/**
 * Pantalla posterior al inicio de sesión cuando la cuenta tiene varios usuarios financieros vinculados.
 * Tras elegir, la sesión solo accede a los datos de ese usuario; también sirve para cambiar de usuario sin cerrar sesión.
 */
export function SeleccionarUsuarioPage() {
  const { sesion, logout } = useAuth()
  const { data, isPending, error, refetch } = useMisUsuariosFinancieros()
  const seleccionar = useSeleccionarUsuarioFinanciero()
  const navigate = useNavigate()
  const location = useLocation()
  const destino = rutaDeRetorno((location.state as { from?: unknown } | null)?.from)

  if (isPending) return <PantallaCargaSesion />
  if (error) return <ErrorDeSesion error={error} onRetry={() => void refetch()} />
  if (data.usuarios.length < 2) return <Navigate to={destino} replace />

  const elegir = (usuarioId: number) => seleccionar.mutate(usuarioId, { onSuccess: () => navigate(destino, { replace: true }) })

  const cerrarSesion = async () => {
    try {
      await logout()
    } finally {
      navigate('/login', { replace: true })
    }
  }

  return (
    <main className="flex min-h-screen items-center justify-center px-4 pt-[max(2.5rem,env(safe-area-inset-top))] pb-[max(2.5rem,env(safe-area-inset-bottom))]">
      <div className="w-full max-w-md">
        <div className="mb-8 flex flex-col items-center text-center">
          <img src="/favicon.svg" alt="" className="mb-3 size-12" />
          <h1 className="text-2xl font-semibold">¿Con qué usuario desea continuar?</h1>
          <p className="mt-1 text-sm text-fg-muted">
            Su cuenta{sesion ? ` @${sesion.userName}` : ''} tiene {data.usuarios.length} usuarios vinculados. Solo verá y podrá modificar los datos del usuario que seleccione.
          </p>
        </div>

        <Card className="p-2">
          {seleccionar.error && (
            <div className="p-2">
              <Alert tone="danger">{mensajeDeError(seleccionar.error)}</Alert>
            </div>
          )}
          <ul className="space-y-1" aria-label="Usuarios vinculados a la cuenta">
            {data.usuarios.map((usuario) => {
              const esActual = usuario.id === data.usuarioActivoId
              const eligiendo = seleccionar.isPending && seleccionar.variables === usuario.id
              return (
                <li key={usuario.id}>
                  <button
                    type="button"
                    onClick={() => elegir(usuario.id)}
                    disabled={seleccionar.isPending}
                    className="flex w-full cursor-pointer items-center gap-3 rounded-xl px-3 py-3 text-left transition-colors hover:bg-surface-muted disabled:cursor-wait disabled:opacity-70"
                  >
                    <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-surface-muted text-sm font-semibold text-fg" aria-hidden>
                      {iniciales(usuario.nombre)}
                    </span>
                    <span className="min-w-0 flex-1">
                      <span className="block truncate font-medium">{usuario.nombre}</span>
                      <span className="tabular block text-xs text-fg-muted">{formatDocumento(usuario.cedula)}</span>
                    </span>
                    {!usuario.activo && <Badge tone="neutral">Inactivo</Badge>}
                    {esActual && (
                      <Badge tone="success" icon={<Check className="size-3" aria-hidden />}>
                        Actual
                      </Badge>
                    )}
                    {eligiendo ? <Loader2 className="size-4 animate-spin text-fg-muted" aria-hidden /> : <ChevronRight className="size-4 text-fg-subtle" aria-hidden />}
                  </button>
                </li>
              )
            })}
          </ul>
        </Card>

        <div className="mt-4 flex justify-center">
          <Button variant="ghost" size="sm" icon={<LogOut className="size-4" />} onClick={cerrarSesion}>
            Cerrar sesión
          </Button>
        </div>
      </div>
    </main>
  )
}
