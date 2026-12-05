import type { ReactNode } from 'react'
import { cn } from '@/shared/lib/cn'
import { Card } from './Card'
import { Skeleton } from './Feedback'

type Tono = 'income' | 'expense' | 'primary' | 'info' | 'neutral'

/* El tono solo tiñe el icono: la métrica se jerarquiza con escala tipográfica, no con color. */
const iconos: Record<Tono, string> = {
  income: 'bg-income-soft text-income',
  expense: 'bg-expense-soft text-expense',
  primary: 'bg-primary-soft text-link',
  info: 'bg-info-soft text-info',
  neutral: 'bg-surface-muted text-fg-muted',
}

interface StatCardProps {
  label: string
  value: ReactNode
  icon: ReactNode
  tone?: Tono
  hint?: ReactNode
  loading?: boolean
}

export function StatCard({ label, value, icon, tone = 'neutral', hint, loading }: StatCardProps) {
  return (
    <Card className="min-w-0 p-6">
      <div className="flex items-start justify-between gap-3">
        <p className="caption text-fg-muted">{label}</p>
        <span className={cn('flex size-9 items-center justify-center rounded-full', iconos[tone])} aria-hidden>
          {icon}
        </span>
      </div>
      {loading ? <Skeleton className="mt-3 h-8 w-32" /> : <p className="tabular mt-2 text-2xl font-semibold [overflow-wrap:anywhere] text-fg xl:text-xl 2xl:text-2xl">{value}</p>}
      {hint && <div className="mt-1 text-xs text-fg-muted">{hint}</div>}
    </Card>
  )
}
