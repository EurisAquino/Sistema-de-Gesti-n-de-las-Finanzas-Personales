import { useEffect, useRef, type ReactNode } from 'react'
import { X } from 'lucide-react'
import { cn } from '@/shared/lib/cn'
import { Button, IconButton } from './Button'

interface ModalProps {
  open: boolean
  onClose: () => void
  title: string
  description?: ReactNode
  children: ReactNode
  footer?: ReactNode
  size?: 'sm' | 'md' | 'lg'
  /** En teléfonos (< 640 px) ocupa toda la pantalla, con las acciones fijas abajo. Para formularios largos y detalles. */
  pantallaCompletaEnMovil?: boolean
}

const anchos = { sm: 'max-w-md', md: 'max-w-xl', lg: 'max-w-3xl' }

/** Diálogo modal basado en <dialog>: foco atrapado, Escape y fondo nativos. */
export function Modal({ open, onClose, title, description, children, footer, size = 'md', pantallaCompletaEnMovil = false }: ModalProps) {
  const completa = pantallaCompletaEnMovil
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  return (
    <dialog
      ref={ref}
      onCancel={(event) => {
        event.preventDefault()
        onClose()
      }}
      onClick={(event) => {
        if (event.target === ref.current) onClose()
      }}
      className={cn(
        'm-auto w-[calc(100%-2rem)] rounded-xl border border-border bg-surface p-0 text-fg shadow-overlay backdrop:bg-black/40 backdrop:backdrop-blur-md',
        anchos[size],
        completa && 'max-sm:m-0 max-sm:h-dvh max-sm:max-h-none max-sm:w-full max-sm:max-w-none max-sm:rounded-none max-sm:border-0',
      )}
    >
      {open && (
        <div className={cn('flex max-h-[85vh] flex-col', completa && 'max-sm:h-full max-sm:max-h-none')}>
          <header
            className={cn(
              'flex items-start justify-between gap-4 border-b border-border px-6 py-5',
              completa && 'max-sm:px-4 max-sm:pt-[calc(1rem+env(safe-area-inset-top))] max-sm:pb-4',
            )}
          >
            <div>
              <h2 className="text-lg font-semibold">{title}</h2>
              {description && <p className="mt-0.5 text-sm text-fg-muted">{description}</p>}
            </div>
            <IconButton label="Cerrar" onClick={onClose} className={cn('-mr-2', completa && 'max-sm:size-11 max-sm:shrink-0')}>
              <X className="size-5" />
            </IconButton>
          </header>
          <div className={cn('overflow-y-auto p-6', completa && 'max-sm:flex-1 max-sm:overscroll-contain max-sm:px-4 max-sm:py-5')}>{children}</div>
          {footer && (
            <footer
              className={cn(
                'flex justify-end gap-3 border-t border-border px-6 py-4',
                completa && 'max-sm:px-4 max-sm:pt-3 max-sm:pb-[calc(0.75rem+env(safe-area-inset-bottom))]',
              )}
            >
              {footer}
            </footer>
          )}
        </div>
      )}
    </dialog>
  )
}

interface ConfirmDialogProps {
  open: boolean
  title: string
  message: ReactNode
  confirmLabel: string
  tone?: 'danger' | 'primary'
  loading?: boolean
  onConfirm: () => void
  onClose: () => void
}

export function ConfirmDialog({ open, title, message, confirmLabel, tone = 'danger', loading, onConfirm, onClose }: ConfirmDialogProps) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      title={title}
      size="sm"
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={loading}>
            Cancelar
          </Button>
          <Button variant={tone} onClick={onConfirm} loading={loading}>
            {confirmLabel}
          </Button>
        </>
      }
    >
      <div className="text-sm text-fg-muted">{message}</div>
    </Modal>
  )
}
