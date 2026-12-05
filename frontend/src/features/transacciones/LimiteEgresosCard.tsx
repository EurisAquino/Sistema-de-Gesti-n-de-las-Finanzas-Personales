import { AlertOctagon, AlertTriangle, CheckCircle2, MinusCircle } from 'lucide-react'
import { formatFecha, formatMoneda } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/Badge'
import { Card } from '@/shared/ui/Card'
import { ProgressBar, Skeleton } from '@/shared/ui/Feedback'
import type { EstadoLimiteEgresos } from './api'
import { describirLimite } from './reglas'

const iconos = {
  success: <CheckCircle2 className="size-3.5" aria-hidden />,
  warning: <AlertTriangle className="size-3.5" aria-hidden />,
  danger: <AlertOctagon className="size-3.5" aria-hidden />,
  neutral: <MinusCircle className="size-3.5" aria-hidden />,
}

export function EstadoLimiteBadge({ estado }: { estado: Pick<EstadoLimiteEgresos, 'nivel' | 'disponible' | 'porcentajeUtilizado'> }) {
  const { tono, titulo } = describirLimite(estado)
  return (
    <Badge tone={tono} icon={iconos[tono]}>
      {titulo}
    </Badge>
  )
}

export function LimiteEgresosCard({ estado, loading }: { estado?: EstadoLimiteEgresos; loading?: boolean }) {
  if (loading || !estado) {
    return (
      <Card className="p-6">
        <Skeleton className="h-5 w-40" />
        <Skeleton className="mt-6 h-10 w-24" />
        <Skeleton className="mt-4 h-2.5 w-full" />
      </Card>
    )
  }

  const descripcion = describirLimite(estado)
  const sinLimite = estado.nivel === 'SinLimite'
  const tonoBarra = descripcion.tono === 'neutral' ? 'success' : descripcion.tono

  return (
    <Card className="flex min-w-0 flex-col p-6">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="min-w-0">
          <h2 className="text-lg font-semibold">Límite de egresos</h2>
          <p className="text-xs text-fg-muted">
            Período {formatFecha(estado.periodoDesde)} – {formatFecha(estado.periodoHasta)}
          </p>
        </div>
        <EstadoLimiteBadge estado={estado} />
      </div>

      {sinLimite ? (
        <p className="mt-6 text-sm text-fg-muted">{descripcion.mensaje}</p>
      ) : (
        <>
          <div className="mt-5 flex items-baseline gap-2">
            <span className="tabular text-4xl font-semibold">{Math.round(estado.porcentajeUtilizado)}%</span>
            <span className="text-sm text-fg-muted">utilizado</span>
          </div>
          <div className="mt-3">
            <ProgressBar value={estado.porcentajeUtilizado} tone={tonoBarra} />
          </div>
          <dl className="mt-4 grid grid-cols-2 gap-3 text-sm">
            <div>
              <dt className="text-fg-muted">Gastado</dt>
              <dd className="tabular font-medium">{formatMoneda(estado.totalEgresos)}</dd>
            </div>
            <div className="text-right">
              <dt className="text-fg-muted">Límite</dt>
              <dd className="tabular font-medium">{formatMoneda(estado.limite)}</dd>
            </div>
          </dl>
          <p className="mt-auto pt-4 text-sm text-fg-muted">{descripcion.mensaje}</p>
        </>
      )}
    </Card>
  )
}
