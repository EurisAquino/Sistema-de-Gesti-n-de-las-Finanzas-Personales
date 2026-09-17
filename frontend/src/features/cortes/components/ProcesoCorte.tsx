import { useState, type ReactNode } from 'react'
import { CalendarCheck, Undo2 } from 'lucide-react'
import { mensajeDeError } from '@/shared/api/httpClient'
import { cn } from '@/shared/lib/cn'
import { NOMBRES_MESES, formatFecha, formatFechaHora, formatMesAnio, formatMoneda } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/Badge'
import { Button, IconButton } from '@/shared/ui/Button'
import { Card, CardHeader } from '@/shared/ui/Card'
import { DataTable, type Column } from '@/shared/ui/DataTable'
import { Alert, EmptyState, Skeleton } from '@/shared/ui/Feedback'
import { Field, Input, Select } from '@/shared/ui/Form'
import { ConfirmDialog } from '@/shared/ui/Modal'
import type { Corte } from '../api'

export interface Periodo {
  anio: number
  mes: number
}

export function periodoAnterior(): Periodo {
  const hoy = new Date()
  const anterior = new Date(hoy.getFullYear(), hoy.getMonth() - 1, 1)
  return { anio: anterior.getFullYear(), mes: anterior.getMonth() + 1 }
}

interface SimulacionCorteCardProps {
  /** Selector de usuario (solo en la vista del administrador). */
  selector?: ReactNode
  periodo: Periodo
  onPeriodoChange: (periodo: Periodo) => void
  /** Si es false se muestra <see cref="sinSeleccion"/> en lugar de la simulación. */
  habilitado: boolean
  sinSeleccion?: ReactNode
  simulacion: { data?: Corte; isLoading: boolean; error: unknown }
  procesando: boolean
  /** Procesa el período; debe invocar alTerminar al finalizar (con éxito o error) para cerrar la confirmación. */
  onProcesar: (alTerminar: () => void) => void
}

/** Elección del período, simulación del corte y confirmación del proceso. */
export function SimulacionCorteCard({ selector, periodo, onPeriodoChange, habilitado, sinSeleccion, simulacion, procesando, onProcesar }: SimulacionCorteCardProps) {
  const [confirmando, setConfirmando] = useState(false)
  const corte = simulacion.data

  return (
    <Card className="h-full">
      <CardHeader title="Procesar corte" description="Revise la simulación antes de cerrar el período." />
      <div className={cn('grid gap-3 p-6', selector ? 'sm:grid-cols-[1fr_7rem_10rem]' : 'grid-cols-[7rem_1fr] sm:max-w-sm')}>
        {selector}
        <Field label="Año">
          {(props) => <Input {...props} type="number" min={2000} max={2100} value={periodo.anio} onChange={(e) => onPeriodoChange({ ...periodo, anio: Number(e.target.value) })} />}
        </Field>
        <Field label="Mes">
          {(props) => (
            <Select {...props} value={periodo.mes} onChange={(e) => onPeriodoChange({ ...periodo, mes: Number(e.target.value) })}>
              {NOMBRES_MESES.map((nombre, i) => (
                <option key={nombre} value={i + 1}>
                  {nombre}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>

      <div className="px-6 pb-6">
        {!habilitado && sinSeleccion}
        {habilitado && simulacion.isLoading && <Skeleton className="h-48 w-full" />}
        {habilitado && Boolean(simulacion.error) && (
          <Alert tone="warning" title="No se puede procesar este período">
            {mensajeDeError(simulacion.error)}
          </Alert>
        )}

        {habilitado && corte && (
          <div className="rounded-2xl border border-border bg-surface-muted/40 p-6">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <p className="font-semibold">{formatMesAnio(corte.anio, corte.mes)}</p>
              <Badge tone="info">
                {formatFecha(corte.fechaDesde)} – {formatFecha(corte.fechaCorte)}
              </Badge>
            </div>
            <dl className="mt-4 space-y-2 text-sm">
              <Linea etiqueta="Balance inicial" valor={formatMoneda(corte.balanceInicial)} />
              <Linea etiqueta="+ Total ingresos" valor={formatMoneda(corte.totalIngresos)} className="text-income" />
              <Linea etiqueta="− Total egresos" valor={formatMoneda(corte.totalEgresos)} className="text-expense" />
            </dl>
            <div className="mt-3 flex items-baseline justify-between border-t border-border pt-3">
              <span className="font-medium">Balance al corte</span>
              <span className={cn('tabular text-2xl font-semibold', corte.balanceAlCorte < 0 && 'text-expense')}>{formatMoneda(corte.balanceAlCorte)}</span>
            </div>
            <Button className="mt-5 w-full" icon={<CalendarCheck className="size-4" />} onClick={() => setConfirmando(true)}>
              Procesar corte
            </Button>
          </div>
        )}
      </div>

      <ConfirmDialog
        open={confirmando}
        tone="primary"
        title="Confirmar corte"
        message={
          <>
            Se cerrará el período de <strong className="text-fg">{formatMesAnio(periodo.anio, periodo.mes)}</strong>. Después no podrán registrarse ni anularse transacciones con fecha igual o anterior al
            corte, salvo que se revierta.
          </>
        }
        confirmLabel="Procesar"
        loading={procesando}
        onConfirm={() => onProcesar(() => setConfirmando(false))}
        onClose={() => setConfirmando(false)}
      />
    </Card>
  )
}

function Linea({ etiqueta, valor, className }: { etiqueta: string; valor: string; className?: string }) {
  return (
    <div className="flex justify-between gap-4">
      <dt className="text-fg-muted">{etiqueta}</dt>
      <dd className={cn('tabular font-medium', className)}>{valor}</dd>
    </div>
  )
}

interface HistorialCortesProps {
  /** Cortes de un único usuario, del más reciente al más antiguo: solo el primero puede revertirse. */
  cortes: Corte[] | undefined
  loading: boolean
  revirtiendo: boolean
  onRevertir: (corte: Corte, alTerminar: () => void) => void
  vacio?: ReactNode
}

export function HistorialCortes({ cortes, loading, revirtiendo, onRevertir, vacio }: HistorialCortesProps) {
  const [porRevertir, setPorRevertir] = useState<Corte>()
  const ultimoId = cortes?.[0]?.id

  const columnas: Column<Corte>[] = [
    { key: 'periodo', header: 'Período', cell: (c) => <span className="font-medium">{formatMesAnio(c.anio, c.mes)}</span> },
    { key: 'rango', header: 'Desde – Corte', cell: (c) => <span className="tabular text-fg-muted">{`${formatFecha(c.fechaDesde)} – ${formatFecha(c.fechaCorte)}`}</span> },
    { key: 'inicial', header: 'Balance inicial', align: 'right', cell: (c) => <span className="tabular">{formatMoneda(c.balanceInicial)}</span> },
    { key: 'ingresos', header: 'Ingresos', align: 'right', cell: (c) => <span className="tabular text-income">{formatMoneda(c.totalIngresos)}</span> },
    { key: 'egresos', header: 'Egresos', align: 'right', cell: (c) => <span className="tabular text-expense">{formatMoneda(c.totalEgresos)}</span> },
    { key: 'balance', header: 'Balance al corte', align: 'right', cell: (c) => <span className={cn('tabular font-semibold', c.balanceAlCorte < 0 && 'text-expense')}>{formatMoneda(c.balanceAlCorte)}</span> },
    {
      key: 'proceso',
      header: 'Procesado',
      cell: (c) => (
        <div className="text-xs text-fg-muted">
          <p>{formatFechaHora(c.fechaProceso)}</p>
          {c.procesadoPor && <p>por @{c.procesadoPor}</p>}
        </div>
      ),
    },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      cell: (c) =>
        c.id === ultimoId && (
          <IconButton label={`Revertir corte de ${formatMesAnio(c.anio, c.mes)}`} onClick={() => setPorRevertir(c)}>
            <Undo2 className="size-4" />
          </IconButton>
        ),
    },
  ]

  return (
    <Card className="mt-4">
      <CardHeader title="Historial de cortes" description="Solo el último corte puede revertirse para reabrir su período." />
      <div className="mt-4">
        <DataTable columns={columnas} rows={cortes} rowKey={(c) => c.id} loading={loading} empty={vacio ?? <EmptyState title="Sin cortes procesados" />} />
      </div>
      <ConfirmDialog
        open={Boolean(porRevertir)}
        title="Revertir corte"
        message={porRevertir && `Se eliminará el corte de ${formatMesAnio(porRevertir.anio, porRevertir.mes)} y su período volverá a quedar abierto.`}
        confirmLabel="Revertir"
        loading={revirtiendo}
        onConfirm={() => porRevertir && onRevertir(porRevertir, () => setPorRevertir(undefined))}
        onClose={() => setPorRevertir(undefined)}
      />
    </Card>
  )
}
