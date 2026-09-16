import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { FileBarChart, FileSpreadsheet, Printer, Scale, TrendingDown, TrendingUp } from 'lucide-react'
import { toast } from 'sonner'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { mensajeDeError } from '@/shared/api/httpClient'
import { cn } from '@/shared/lib/cn'
import { exportarExcel } from '@/shared/lib/excel'
import { formatFecha, formatMesAnio, formatMesCorto, formatMoneda, rangos, toFechaIso } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Card, CardHeader } from '@/shared/ui/Card'
import { BalanceChart, IngresosEgresosChart } from '@/shared/ui/charts'
import { DataTable, type Column } from '@/shared/ui/DataTable'
import { EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { Field, Input, Select } from '@/shared/ui/Form'
import { StatCard } from '@/shared/ui/StatCard'
import { reporteCortesQuery, type Corte, type FiltroReporteCortes } from './api'

export function ReporteCortesPage() {
  const { usuarios } = useUsuarioActivo()
  const anioActual = new Date().getFullYear()
  const [filtro, setFiltro] = useState<FiltroReporteCortes>(rangos.anio(anioActual))
  const { data, isLoading } = useQuery(reporteCortesQuery(filtro))

  const actualizar = (cambios: Partial<FiltroReporteCortes>) => setFiltro((actual) => ({ ...actual, ...cambios }))
  const cortesAscendentes = useMemo(() => [...(data?.cortes ?? [])].reverse(), [data])

  const porPeriodo = useMemo(() => {
    const mapa = new Map<string, { etiqueta: string; ingresos: number; egresos: number }>()
    for (const c of cortesAscendentes) {
      const clave = `${c.anio}-${c.mes}`
      const punto = mapa.get(clave) ?? { etiqueta: formatMesCorto(c.anio, c.mes), ingresos: 0, egresos: 0 }
      punto.ingresos += c.totalIngresos
      punto.egresos += c.totalEgresos
      mapa.set(clave, punto)
    }
    return [...mapa.values()]
  }, [cortesAscendentes])

  const [exportando, setExportando] = useState(false)

  const exportar = async () => {
    if (!data) return
    setExportando(true)
    try {
      await exportarExcel<Corte>({
        archivo: `reporte-cortes-${toFechaIso(new Date())}`,
        hoja: 'Cortes',
        titulo: 'Reporte de cortes mensuales',
        detalles: [
          `Usuario: ${usuarios.find((u) => u.id === filtro.usuarioId)?.nombre ?? 'Todos'}`,
          `Fecha de corte: ${filtro.desde ? formatFecha(filtro.desde) : 'Inicio'} – ${filtro.hasta ? formatFecha(filtro.hasta) : 'Hoy'}`,
          `${data.cantidadCortes} cortes`,
        ],
        filas: data.cortes,
        columnas: [
          { titulo: 'Período', valor: (c) => formatMesAnio(c.anio, c.mes), ancho: 18 },
          { titulo: 'Usuario', valor: (c) => c.usuario },
          { titulo: 'Desde', valor: (c) => c.fechaDesde, tipo: 'fecha' },
          { titulo: 'Fecha de corte', valor: (c) => c.fechaCorte, tipo: 'fecha', ancho: 15 },
          { titulo: 'Balance inicial', valor: (c) => c.balanceInicial, tipo: 'moneda' },
          { titulo: 'Total ingresos', valor: (c) => c.totalIngresos, tipo: 'moneda', total: true },
          { titulo: 'Total egresos', valor: (c) => c.totalEgresos, tipo: 'moneda', total: true },
          { titulo: 'Balance al corte', valor: (c) => c.balanceAlCorte, tipo: 'moneda' },
          { titulo: 'Procesado', valor: (c) => c.fechaProceso, tipo: 'fechaHora' },
          { titulo: 'Procesado por', valor: (c) => c.procesadoPor },
        ],
      })
      toast.success('Reporte exportado a Excel.')
    } catch (error) {
      toast.error(mensajeDeError(error))
    } finally {
      setExportando(false)
    }
  }

  const columnas: Column<Corte>[] = [
    { key: 'periodo', header: 'Período', cell: (c) => <span className="font-medium">{formatMesAnio(c.anio, c.mes)}</span> },
    { key: 'usuario', header: 'Usuario', cell: (c) => c.usuario },
    { key: 'rango', header: 'Desde – Corte', cell: (c) => <span className="tabular whitespace-nowrap text-fg-muted">{`${formatFecha(c.fechaDesde)} – ${formatFecha(c.fechaCorte)}`}</span> },
    { key: 'inicial', header: 'Balance inicial', align: 'right', cell: (c) => <span className="tabular">{formatMoneda(c.balanceInicial)}</span> },
    { key: 'ingresos', header: 'Ingresos', align: 'right', cell: (c) => <span className="tabular text-income">{formatMoneda(c.totalIngresos)}</span> },
    { key: 'egresos', header: 'Egresos', align: 'right', cell: (c) => <span className="tabular text-expense">{formatMoneda(c.totalEgresos)}</span> },
    { key: 'balance', header: 'Balance al corte', align: 'right', cell: (c) => <span className={cn('tabular font-semibold', c.balanceAlCorte < 0 && 'text-expense')}>{formatMoneda(c.balanceAlCorte)}</span> },
    { key: 'procesadoPor', header: 'Procesado por', cell: (c) => <span className="text-fg-muted">{c.procesadoPor ? `@${c.procesadoPor}` : '—'}</span> },
  ]

  return (
    <>
      <PageHeader
        title="Reporte de cortes"
        description="Cortes procesados entre fechas y por usuario."
        actions={
          <>
            <Button variant="secondary" icon={<Printer className="size-4" />} onClick={() => window.print()}>
              Imprimir
            </Button>
            <Button variant="secondary" icon={<FileSpreadsheet className="size-4" />} onClick={exportar} loading={exportando} disabled={!data?.cantidadCortes}>
              Exportar Excel
            </Button>
          </>
        }
      />

      <Card className="no-print mb-4 flex flex-wrap items-end gap-3 p-4">
        <Field label="Usuario" className="w-full sm:w-56">
          {(props) => (
            <Select {...props} value={filtro.usuarioId ?? ''} onChange={(e) => actualizar({ usuarioId: Number(e.target.value) || undefined })}>
              <option value="">Todos los usuarios</option>
              {usuarios.map((u) => (
                <option key={u.id} value={u.id}>
                  {u.nombre}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Fecha de corte desde" className="w-full sm:w-44">
          {(props) => <Input {...props} type="date" value={filtro.desde ?? ''} onChange={(e) => actualizar({ desde: e.target.value || undefined })} />}
        </Field>
        <Field label="Hasta" className="w-full sm:w-44">
          {(props) => <Input {...props} type="date" value={filtro.hasta ?? ''} onChange={(e) => actualizar({ hasta: e.target.value || undefined })} />}
        </Field>
        <div className="flex flex-wrap gap-1">
          <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.anio(anioActual))}>
            Este año
          </Button>
          <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.anio(anioActual - 1))}>
            Año anterior
          </Button>
          <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.ultimosDias(365))}>
            Últimos 12 meses
          </Button>
          <Button size="sm" variant="ghost" onClick={() => actualizar({ desde: undefined, hasta: undefined })}>
            Todo
          </Button>
        </div>
      </Card>

      <div className="mb-4 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="Cortes" value={data?.cantidadCortes ?? 0} icon={<FileBarChart className="size-4" />} tone="info" loading={isLoading} />
        <StatCard label="Total ingresos" value={formatMoneda(data?.totalIngresos ?? 0)} icon={<TrendingUp className="size-4" />} tone="income" loading={isLoading} />
        <StatCard label="Total egresos" value={formatMoneda(data?.totalEgresos ?? 0)} icon={<TrendingDown className="size-4" />} tone="expense" loading={isLoading} />
        <StatCard label="Resultado neto" value={formatMoneda(data?.resultadoNeto ?? 0)} icon={<Scale className="size-4" />} tone="primary" loading={isLoading} />
      </div>

      {porPeriodo.length > 0 && (
        <div className={cn('mb-4 grid gap-4', filtro.usuarioId && 'lg:grid-cols-2')}>
          <Card>
            <CardHeader title="Ingresos vs. egresos por período" />
            <div className="p-3">
              <IngresosEgresosChart datos={porPeriodo} />
            </div>
          </Card>
          {filtro.usuarioId && (
            <Card>
              <CardHeader title="Evolución del balance al corte" />
              <div className="p-3">
                <BalanceChart datos={cortesAscendentes.map((c) => ({ etiqueta: formatMesCorto(c.anio, c.mes), balance: c.balanceAlCorte }))} />
              </div>
            </Card>
          )}
        </div>
      )}

      <Card>
        <DataTable
          columns={columnas}
          rows={data?.cortes}
          rowKey={(c) => c.id}
          loading={isLoading}
          empty={<EmptyState title="No hay cortes en el rango" description="Ajuste los filtros o procese cortes desde la opción Proceso de corte." />}
        />
      </Card>
    </>
  )
}
