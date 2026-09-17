import type { ReactNode } from 'react'
import { cn } from '@/shared/lib/cn'

export type Tono = 'neutral' | 'solid' | 'outline' | 'success' | 'danger' | 'warning' | 'info' | 'primary'

/* Etiqueta en píldora (DESIGN.md · tags 980px). El azul de acción nunca es texto: el tono
   `primary` usa el azul de enlace sobre su tinte. */
const tonos: Record<Tono, string> = {
  neutral: 'bg-surface-muted text-fg',
  solid: 'bg-fg text-bg',
  outline: 'border border-border text-fg',
  primary: 'bg-primary-soft text-link',
  success: 'bg-income-soft text-income',
  danger: 'bg-expense-soft text-expense',
  warning: 'bg-warning-soft text-warning',
  info: 'bg-info-soft text-info',
}

export function Badge({ tone = 'neutral', icon, children, className }: { tone?: Tono; icon?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <span className={cn('inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs whitespace-nowrap', tonos[tone], className)}>
      {icon}
      {children}
    </span>
  )
}

export function EstadoBadge({ activo }: { activo: boolean }) {
  return (
    <Badge tone={activo ? 'success' : 'neutral'}>
      <span className={cn('size-1.5 rounded-full', activo ? 'bg-income' : 'bg-fg-subtle')} aria-hidden />
      {activo ? 'Activo' : 'Inactivo'}
    </Badge>
  )
}
