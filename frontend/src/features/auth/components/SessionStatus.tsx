import { Loader2, RefreshCw, WifiOff } from 'lucide-react'
import { mensajeDeError } from '@/shared/api/httpClient'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { EmptyState } from '@/shared/ui/Feedback'

/** Se muestra mientras se determina la sesión, para no exponer contenido protegido antes de tiempo. */
export function PantallaCargaSesion() {
  return (
    <div className="flex min-h-screen items-center justify-center" role="status" aria-live="polite">
      <div className="flex items-center gap-3 text-sm text-fg-muted">
        <Loader2 className="size-5 animate-spin text-fg-muted" aria-hidden />
        Verificando sesión…
      </div>
    </div>
  )
}

export function ErrorDeSesion({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <div className="flex min-h-screen items-center justify-center px-4">
      <Card className="w-full max-w-md">
        <EmptyState
          icon={<WifiOff className="size-6" />}
          title="No se pudo verificar la sesión"
          description={mensajeDeError(error)}
          action={
            <Button icon={<RefreshCw className="size-4" />} onClick={onRetry}>
              Reintentar
            </Button>
          }
        />
      </Card>
    </div>
  )
}
