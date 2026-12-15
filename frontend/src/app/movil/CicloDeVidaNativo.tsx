import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import { App } from '@capacitor/app'
import { useQueryClient } from '@tanstack/react-query'
import { Loader2, RefreshCw, WifiOff } from 'lucide-react'
import { mensajeDeError } from '@/shared/api/httpClient'
import { Button } from '@/shared/ui/Button'
import { revalidarSesion } from './revalidarSesion'

type Estado = { fase: 'visible' } | { fase: 'cubierta' } | { fase: 'verificando' } | { fase: 'error'; error: unknown }

/**
 * Privacidad y reanudación de la app instalada (FIO-04). Solo existe en la compilación móvil.
 * - Al perder el foco cubre la interfaz; en el selector de apps la cubre además PrivacyScreen desde la capa nativa.
 * - Al volver de segundo plano mantiene la cubierta hasta confirmar con la API la sesión y el usuario financiero activo.
 *   Si la sesión expiró se vuelve al inicio de sesión; si cambió la identidad o el usuario, la app se reinicia.
 */
export function CicloDeVidaNativo() {
  const queryClient = useQueryClient()
  const [estado, setEstado] = useState<Estado>({ fase: 'visible' })
  const fueAlFondo = useRef(false)
  const verificacion = useRef<Promise<void> | null>(null)

  // Una sola comprobación a la vez, aunque iOS notifique varias veces la reanudación.
  const verificar = useCallback(() => {
    verificacion.current ??= (async () => {
      setEstado({ fase: 'verificando' })
      try {
        if ((await revalidarSesion(queryClient)) === 'cambiada') {
          window.location.reload()
          return
        }
        fueAlFondo.current = false
        setEstado({ fase: 'visible' })
      } catch (error) {
        setEstado({ fase: 'error', error })
      } finally {
        verificacion.current = null
      }
    })()
    return verificacion.current
  }, [queryClient])

  useEffect(() => {
    const suscripciones = [
      App.addListener('appStateChange', ({ isActive }) => {
        if (!isActive) {
          // Síncrono: la cubierta queda pintada antes de que la app pase a segundo plano.
          flushSync(() => setEstado((actual) => (actual.fase === 'visible' ? { fase: 'cubierta' } : actual)))
        } else if (fueAlFondo.current) {
          void verificar()
        } else {
          // Solo perdió el foco un momento (Centro de control, una alerta del sistema): no hace falta consultar la API.
          setEstado((actual) => (actual.fase === 'cubierta' ? { fase: 'visible' } : actual))
        }
      }),
      App.addListener('pause', () => {
        fueAlFondo.current = true
      }),
    ]
    return () => suscripciones.forEach((suscripcion) => void suscripcion.then((handle) => handle.remove()))
  }, [verificar])

  if (estado.fase === 'visible') return null
  return <Cubierta estado={estado} onReintentar={() => void verificar()} />
}

/** <dialog> modal: está en la capa superior, así que también tapa formularios y detalles abiertos, y deja inerte lo de abajo. */
function Cubierta({ estado, onReintentar }: { estado: Exclude<Estado, { fase: 'visible' }>; onReintentar: () => void }) {
  const ref = useRef<HTMLDialogElement>(null)

  useLayoutEffect(() => {
    const dialog = ref.current
    if (dialog && !dialog.open) dialog.showModal()
    return () => dialog?.close()
  }, [])

  return (
    <dialog
      ref={ref}
      aria-label="Finora"
      onCancel={(event) => event.preventDefault()}
      className="fixed inset-0 m-0 size-full max-h-none max-w-none border-0 bg-bg p-0 text-fg backdrop:bg-bg"
    >
      <div className="pt-safe pb-safe flex h-full flex-col items-center justify-center gap-6 px-6 text-center">
        <img src="/favicon.svg" alt="" className="size-14" />
        {estado.fase === 'verificando' && (
          <p className="flex items-center gap-3 text-sm text-fg-muted" role="status" aria-live="polite">
            <Loader2 className="size-5 animate-spin" aria-hidden />
            Verificando sesión…
          </p>
        )}
        {estado.fase === 'error' && (
          <div className="flex max-w-sm flex-col items-center gap-3" role="alert">
            <span className="flex size-12 items-center justify-center rounded-full bg-surface-muted text-fg-muted">
              <WifiOff className="size-6" aria-hidden />
            </span>
            <p className="text-lg font-semibold">No se pudo verificar la sesión</p>
            <p className="text-sm text-fg-muted">{mensajeDeError(estado.error)} Sus datos permanecen ocultos hasta comprobarla.</p>
            <Button icon={<RefreshCw className="size-4" />} onClick={onReintentar} className="mt-2">
              Reintentar
            </Button>
          </div>
        )}
      </div>
    </dialog>
  )
}
