import { ArrowDownLeft, ArrowUpRight, Scale, TrendingDown, TrendingUp, Wallet } from 'lucide-react'
import { Link } from 'react-router'
import type { ConsultaTransacciones, EstadoLimiteEgresos, ResumenTransacciones } from '@/features/transacciones/api'
import { LimiteEgresosCard } from '@/features/transacciones/LimiteEgresosCard'
import { cn } from '@/shared/lib/cn'
import { formatFecha, formatMesAnio, formatMesCorto, formatMoneda } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/Badge'
import { Card, CardHeader } from '@/shared/ui/Card'
import { IngresosEgresosChart, RankingBarras } from '@/shared/ui/charts'
import { EmptyState, Skeleton } from '@/shared/ui/Feedback'
import { StatCard } from '@/shared/ui/StatCard'

interface ConsultaDe<T> {
  data?: T
  isLoading: boolean
}

interface ResumenFinancieroProps {
  resumen: ConsultaDe<ResumenTransacciones>
  limite: ConsultaDe<EstadoLimiteEgresos>
  ultimas: ConsultaDe<ConsultaTransacciones>
  enlaceTransacciones: string
}

/** Indicadores de un usuario financiero. Lo usan el tablero del administrador y "Mi resumen" con sus propias consultas. */
export function ResumenFinanciero({ resumen, limite, ultimas, enlaceTransacciones }: ResumenFinancieroProps) {
  const datos = resumen.data
  const mesActual = datos?.porMes.at(-1)
  const cargando = resumen.isLoading

  return (
    <div className="min-w-0 space-y-4">
      {/* grid-cols-1 (minmax(0, 1fr)) evita que en móvil la grilla crezca al ancho de su contenido y desborde la página. */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Ingresos del mes"
          value={formatMoneda(mesActual?.ingresos ?? 0)}
          icon={<TrendingUp className="size-4" />}
          tone="income"
          loading={cargando}
          hint={mesActual && formatMesAnio(mesActual.anio, mesActual.mes)}
        />
        <StatCard label="Egresos del mes" value={formatMoneda(mesActual?.egresos ?? 0)} icon={<TrendingDown className="size-4" />} tone="expense" loading={cargando} hint={mesActual && formatMesAnio(mesActual.anio, mesActual.mes)} />
        <StatCard label="Balance del mes" value={formatMoneda((mesActual?.ingresos ?? 0) - (mesActual?.egresos ?? 0))} icon={<Scale className="size-4" />} tone="primary" loading={cargando} />
        <StatCard
          label="Balance 6 meses"
          value={formatMoneda(datos?.balance ?? 0)}
          icon={<Wallet className="size-4" />}
          tone="info"
          loading={cargando}
          hint={datos && `${datos.cantidadTransacciones} transacciones`}
        />
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <Card className="min-w-0 lg:col-span-2">
          <CardHeader title="Ingresos vs. egresos" description="Totales mensuales de transacciones activas." />
          <div className="p-3">
            {cargando ? <Skeleton className="m-2 h-64" /> : <IngresosEgresosChart datos={(datos?.porMes ?? []).map((m) => ({ etiqueta: formatMesCorto(m.anio, m.mes), ingresos: m.ingresos, egresos: m.egresos }))} />}
          </div>
        </Card>
        <LimiteEgresosCard estado={limite.data} loading={limite.isLoading} />
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
        <Card>
          <CardHeader title="Egresos por renglón" description="Distribución en los últimos 6 meses." />
          <div className="p-6">
            {cargando && <Skeleton className="h-40" />}
            {datos && datos.egresosPorRenglon.length === 0 && <EmptyState title="Sin egresos registrados" />}
            {datos && datos.egresosPorRenglon.length > 0 && <RankingBarras datos={datos.egresosPorRenglon.slice(0, 6)} total={datos.totalEgresos} />}
          </div>
        </Card>

        <Card>
          <CardHeader
            title="Últimas transacciones"
            actions={
              <Link to={enlaceTransacciones} className="text-sm text-link underline-offset-4 hover:underline">
                Ver todas
              </Link>
            }
          />
          <ul className="divide-y divide-border px-6 py-2">
            {ultimas.isLoading && Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="my-3 h-10" />)}
            {ultimas.data?.items.length === 0 && <EmptyState title="Aún no hay transacciones" />}
            {ultimas.data?.items.map((t) => (
              <li key={t.id} className="flex items-center gap-3 py-3">
                <span
                  className={cn('flex size-9 shrink-0 items-center justify-center rounded-full', t.tipo === 'Ingreso' ? 'bg-income-soft text-income' : 'bg-expense-soft text-expense')}
                  title={t.tipo}
                  aria-hidden
                >
                  {t.tipo === 'Ingreso' ? <ArrowDownLeft className="size-4" /> : <ArrowUpRight className="size-4" />}
                </span>
                <div className="min-w-0 flex-1">
                  {/* En pantallas angostas la etiqueta pasa a la línea siguiente en lugar de recortar el concepto. */}
                  <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-0.5">
                    <p className="max-w-full truncate text-sm font-medium">{t.concepto}</p>
                    <Badge tone={t.tipo === 'Ingreso' ? 'success' : 'danger'} className="shrink-0">
                      {t.tipo}
                    </Badge>
                  </div>
                  <p className="truncate text-xs text-fg-muted">
                    {formatFecha(t.fechaTransaccion)} · {t.tipoPago}
                  </p>
                </div>
                <span className={cn('tabular shrink-0 text-sm font-semibold whitespace-nowrap', t.tipo === 'Ingreso' && 'text-income')}>
                  {t.tipo === 'Ingreso' ? '+' : '−'}
                  {formatMoneda(t.monto)}
                </span>
              </li>
            ))}
          </ul>
        </Card>
      </div>
    </div>
  )
}
