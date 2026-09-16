import type { ReactNode } from 'react'
import { cn } from '@/shared/lib/cn'

export type Tono = 'neutral' | 'success' | 'danger' | 'warning' | 'info' | 'primary'

const tonos: Record<Tono, string> = {
  neutral: 'bg-surface-muted text-fg-muted',
  success: 'bg-income-soft text-income',
  danger: 'bg-expense-soft text-expense',
  warning: 'bg-warning-soft text-warning',
  info: 'bg-info-soft text-info',
  primary: 'bg-primary-soft text-primary',
}

export function Badge({ tone = 'neutral', icon, children, className }: { tone?: Tono; icon?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <span className={cn('inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-medium whitespace-nowrap', tonos[tone], className)}>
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
