import type { ReactNode } from 'react'
import { AlertTriangle, Info, Inbox } from 'lucide-react'
import { cn } from '@/shared/lib/cn'

interface PageHeaderProps {
  title: string
  description?: ReactNode
  actions?: ReactNode
  /** Instrucción breve que se muestra justo debajo de las acciones. */
  actionsHint?: ReactNode
}

export function PageHeader({ title, description, actions, actionsHint }: PageHeaderProps) {
  return (
    <div className="mb-8 flex flex-wrap items-end justify-between gap-4">
      <div className="min-w-0">
        <h1 className="text-3xl font-semibold [overflow-wrap:anywhere] text-fg sm:text-4xl">{title}</h1>
        {description && <p className="mt-2 text-base font-light text-fg sm:text-lg">{description}</p>}
      </div>
      {actions && (
        <div className="no-print flex max-w-full flex-col gap-2 sm:items-end">
          <div className="flex flex-wrap items-center gap-3">{actions}</div>
          {actionsHint && <p className="max-w-sm text-xs text-fg-muted sm:text-right">{actionsHint}</p>}
        </div>
      )}
    </div>
  )
}

export function EmptyState({ title, description, action, icon }: { title: string; description?: string; action?: ReactNode; icon?: ReactNode }) {
  return (
    <div className="flex flex-col items-center justify-center px-6 py-14 text-center">
      <div className="mb-3 flex size-12 items-center justify-center rounded-full bg-surface-muted text-fg-muted">{icon ?? <Inbox className="size-6" />}</div>
      <p className="text-lg font-semibold text-fg">{title}</p>
      {description && <p className="mt-1 max-w-sm text-sm text-fg-muted">{description}</p>}
      {action && <div className="mt-4">{action}</div>}
    </div>
  )
}

export function Skeleton({ className }: { className?: string }) {
  return <div className={cn('animate-pulse rounded-lg bg-surface-muted', className)} />
}

export function Alert({ tone = 'warning', title, children }: { tone?: 'warning' | 'danger' | 'info'; title?: string; children: ReactNode }) {
  const estilos = {
    warning: 'border-warning/25 bg-warning-soft text-warning',
    danger: 'border-expense/25 bg-expense-soft text-expense',
    info: 'border-info/25 bg-info-soft text-info',
  }
  const Icono = tone === 'info' ? Info : AlertTriangle

  return (
    <div role={tone === 'info' ? 'status' : 'alert'} className={cn('flex gap-3 rounded-lg border px-4 py-3 text-sm', estilos[tone])}>
      <Icono className="mt-0.5 size-4 shrink-0" aria-hidden />
      <div>
        {title && <p className="font-semibold">{title}</p>}
        <div className={cn(title && 'mt-0.5', 'opacity-90')}>{children}</div>
      </div>
    </div>
  )
}

export function ProgressBar({ value, tone }: { value: number; tone: 'success' | 'warning' | 'danger' }) {
  const colores = { success: 'bg-income', warning: 'bg-warning', danger: 'bg-expense' }
  return (
    <div className="h-2.5 w-full overflow-hidden rounded-full bg-surface-muted" role="progressbar" aria-valuenow={Math.round(value)} aria-valuemin={0} aria-valuemax={100}>
      <div className={cn('h-full rounded-full transition-[width] duration-500', colores[tone])} style={{ width: `${Math.min(Math.max(value, 0), 100)}%` }} />
    </div>
  )
}
