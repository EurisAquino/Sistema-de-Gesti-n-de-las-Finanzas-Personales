import { useEffect, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ArrowDownLeft, ArrowUpRight, Ban, FileSpreadsheet, Pencil, Plus, RotateCcw, SlidersHorizontal } from 'lucide-react'
import { toast } from 'sonner'
import { useCatalogo } from '@/features/catalogos/api'
import { useEgresos } from '@/features/egresos/api'
import { useIngresos } from '@/features/ingresos/api'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { mensajeDeError } from '@/shared/api/httpClient'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { cn } from '@/shared/lib/cn'
import { exportarExcel } from '@/shared/lib/excel'
import { formatFecha, formatMoneda, rangos, toFechaIso } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/Badge'
import { Button, IconButton } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { DataTable, Pagination, type Column, type SortState } from '@/shared/ui/DataTable'
import { PageHeader } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Select } from '@/shared/ui/Form'
import { ConfirmDialog } from '@/shared/ui/Modal'
import {
  consultaTransaccionesQuery,
  obtenerTodasLasTransacciones,
  useAnularTransaccion,
  type EstadoTransaccion,
  type FiltroTransacciones,
  type OrdenTransacciones,
  type TipoTransaccion,
  type Transaccion,
} from './api'
import { AyudaRegistro } from './AyudaRegistro'
import { DetalleTransaccion } from './DetalleTransaccion'
import { TransaccionForm } from './TransaccionForm'

type FiltrosEditables = Omit<FiltroTransacciones, 'pagina' | 'tamanoPagina' | 'ordenarPor' | 'descendente'>

const TAMANO_PAGINA = 15
const ordenPorColumna: Record<string, OrdenTransacciones> = { id: 'Numero', fecha: 'Fecha', monto: 'Monto' }

export function TransaccionesPage() {
  const { usuario, usuarios } = useUsuarioActivo()
  const [filtros, setFiltros] = useState<FiltrosEditables>({ usuarioId: usuario?.id })
  const [pagina, setPagina] = useState(1)
  const [orden, setOrden] = useState<SortState>({ key: 'fecha', descending: true })
  const [masFiltros, setMasFiltros] = useState(false)
  const [registrando, setRegistrando] = useState(false)
  const [editando, setEditando] = useState<Transaccion>()
  const [detalle, setDetalle] = useState<Transaccion>()
  const [porAnular, setPorAnular] = useState<Transaccion>()
  const [exportando, setExportando] = useState(false)
  const usuarioAplicado = useRef(Boolean(usuario))

  // Al cargar los usuarios por primera vez se filtra por el usuario activo.
  useEffect(() => {
    if (!usuarioAplicado.current && usuario) {
      usuarioAplicado.current = true
      setFiltros((actual) => ({ ...actual, usuarioId: usuario.id }))
    }
  }, [usuario])

  const tiposEgreso = useCatalogo('tipos-egreso')
  const tiposIngreso = useCatalogo('tipos-ingreso')
  const renglones = useCatalogo('renglones-egreso')
  const tiposPago = useCatalogo('tipos-pago')
  const egresos = useEgresos()
  const ingresos = useIngresos()
  const anular = useAnularTransaccion()

  const filtrosDiferidos = useDebouncedValue(filtros, 350)
  const consulta: FiltroTransacciones = {
    ...filtrosDiferidos,
    pagina,
    tamanoPagina: TAMANO_PAGINA,
    ordenarPor: ordenPorColumna[orden.key],
    descendente: orden.descending,
  }
  const { data, isLoading, isFetching } = useQuery(consultaTransaccionesQuery(consulta))

  const actualizar = (cambios: Partial<FiltrosEditables>) => {
    setFiltros((actual) => ({ ...actual, ...cambios }))
    setPagina(1)
  }

  const cambiarTipo = (tipo: TipoTransaccion | 'Todos') =>
    actualizar({ tipo: tipo === 'Todos' ? undefined : tipo, conceptoId: undefined, tipoConceptoId: undefined, renglonEgresoId: undefined })

  const limpiar = () => {
    setFiltros({ usuarioId: usuario?.id })
    setPagina(1)
  }

  const filtrosAvanzadosActivos = [filtros.conceptoId, filtros.tipoConceptoId, filtros.renglonEgresoId, filtros.tipoPagoId, filtros.estado, filtros.montoMinimo, filtros.montoMaximo, filtros.buscar].filter(
    (valor) => valor !== undefined && valor !== '',
  ).length

  const exportar = async () => {
    setExportando(true)
    try {
      const f = filtrosDiferidos
      const todas = await obtenerTodasLasTransacciones({ ...f, ordenarPor: ordenPorColumna[orden.key], descendente: orden.descending })
      const activa = (t: Transaccion, tipo: TipoTransaccion) => (t.estado === 'Activa' && t.tipo === tipo ? t.monto : null)

      await exportarExcel<Transaccion>({
        archivo: `transacciones-${toFechaIso(new Date())}`,
        hoja: 'Transacciones',
        titulo: 'Consulta de transacciones',
        detalles: [
          `Usuario: ${usuarios.find((u) => u.id === f.usuarioId)?.nombre ?? 'Todos'}`,
          `Período: ${f.desde ? formatFecha(f.desde) : 'Inicio'} – ${f.hasta ? formatFecha(f.hasta) : 'Hoy'}`,
          `Tipo: ${f.tipo ?? 'Todos'}`,
          `Estado: ${f.estado ?? 'Todos'}`,
          `${todas.length} registros`,
        ],
        filas: todas,
        columnas: [
          { titulo: 'No.', valor: (t) => t.id, tipo: 'numero', ancho: 8 },
          { titulo: 'Fecha', valor: (t) => t.fechaTransaccion, tipo: 'fecha' },
          { titulo: 'Tipo', valor: (t) => t.tipo, ancho: 10 },
          { titulo: 'Usuario', valor: (t) => t.usuario },
          { titulo: 'Concepto', valor: (t) => t.concepto },
          { titulo: 'Clasificación', valor: (t) => t.tipoConcepto },
          { titulo: 'Renglón', valor: (t) => t.renglonEgreso },
          { titulo: 'Tipo de pago', valor: (t) => t.tipoPago },
          { titulo: 'No. tarjeta', valor: (t) => t.numeroTarjeta, ancho: 21 },
          { titulo: 'Monto', valor: (t) => t.monto, tipo: 'moneda' },
          { titulo: 'Ingresos (activas)', valor: (t) => activa(t, 'Ingreso'), tipo: 'moneda', total: true },
          { titulo: 'Egresos (activas)', valor: (t) => activa(t, 'Egreso'), tipo: 'moneda', total: true },
          { titulo: 'Estado', valor: (t) => t.estado, ancho: 10 },
          { titulo: 'Comentario', valor: (t) => t.comentario, ancho: 40 },
          { titulo: 'Fecha de registro', valor: (t) => t.fechaRegistro, tipo: 'fechaHora' },
        ],
      })
      toast.success(`${todas.length} transacciones exportadas a Excel.`)
    } catch (error) {
      toast.error(mensajeDeError(error))
    } finally {
      setExportando(false)
    }
  }

  const confirmarAnulacion = () => {
    if (!porAnular) return
    anular.mutate(porAnular.id, {
      onSuccess: () => {
        toast.success(`Transacción No. ${porAnular.id} anulada.`)
        setPorAnular(undefined)
      },
      onError: (error) => toast.error(mensajeDeError(error)),
    })
  }

  const conceptos = filtros.tipo === 'Ingreso' ? ingresos.data : filtros.tipo === 'Egreso' ? egresos.data : undefined
  const tiposConcepto = filtros.tipo === 'Ingreso' ? tiposIngreso.data : filtros.tipo === 'Egreso' ? tiposEgreso.data : undefined

  const columnas: Column<Transaccion>[] = [
    { key: 'id', header: 'No.', sortable: true, cell: (t) => <span className="tabular text-fg-muted">#{t.id}</span> },
    { key: 'fecha', header: 'Fecha', sortable: true, cell: (t) => <span className="tabular whitespace-nowrap">{formatFecha(t.fechaTransaccion)}</span> },
    {
      key: 'concepto',
      header: 'Concepto',
      cell: (t) => (
        <div className="flex items-center gap-3">
          <span
            className={cn('flex size-8 shrink-0 items-center justify-center rounded-lg', t.tipo === 'Ingreso' ? 'bg-income-soft text-income' : 'bg-expense-soft text-expense')}
            title={t.tipo}
            aria-hidden
          >
            {t.tipo === 'Ingreso' ? <ArrowDownLeft className="size-4" /> : <ArrowUpRight className="size-4" />}
          </span>
          <div className="min-w-0">
            <div className="flex min-w-0 items-center gap-2">
              <p className={cn('truncate font-medium', t.estado === 'Anulada' && 'text-fg-muted line-through')}>{t.concepto}</p>
              <Badge tone={t.tipo === 'Ingreso' ? 'success' : 'danger'} className="shrink-0">
                {t.tipo}
              </Badge>
            </div>
            <p className="truncate text-xs text-fg-muted">{[t.tipoConcepto, t.renglonEgreso].filter(Boolean).join(' · ')}</p>
          </div>
        </div>
      ),
    },
    { key: 'usuario', header: 'Usuario', cell: (t) => <span className="text-fg-muted">{t.usuario}</span> },
    {
      key: 'pago',
      header: 'Pago',
      cell: (t) => (
        <div>
          <p>{t.tipoPago}</p>
          {t.numeroTarjeta && <p className="tabular text-xs text-fg-muted">{t.numeroTarjeta}</p>}
        </div>
      ),
    },
    {
      key: 'monto',
      header: 'Monto',
      align: 'right',
      sortable: true,
      cell: (t) => (
        <span className={cn('tabular font-semibold whitespace-nowrap', t.estado === 'Anulada' ? 'text-fg-muted line-through' : t.tipo === 'Ingreso' ? 'text-income' : 'text-fg')}>
          {t.tipo === 'Ingreso' ? '+' : '−'}
          {formatMoneda(t.monto)}
        </span>
      ),
    },
    { key: 'estado', header: 'Estado', cell: (t) => <Badge tone={t.estado === 'Activa' ? 'success' : 'neutral'}>{t.estado}</Badge> },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      cell: (t) =>
        t.estado === 'Activa' && (
          <div className="flex justify-end gap-1">
            <IconButton
              label={`Editar transacción ${t.id}`}
              onClick={(event) => {
                event.stopPropagation()
                setEditando(t)
              }}
            >
              <Pencil className="size-4" />
            </IconButton>
            <IconButton
              label={`Anular transacción ${t.id}`}
              onClick={(event) => {
                event.stopPropagation()
                setPorAnular(t)
              }}
            >
              <Ban className="size-4" />
            </IconButton>
          </div>
        ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Transacciones"
        description="Registro, edición y consulta por criterios de ingresos y egresos."
        actionsHint={<AyudaRegistro />}
        actions={
          <>
            <Button variant="secondary" icon={<FileSpreadsheet className="size-4" />} onClick={exportar} loading={exportando} disabled={!data?.totalRegistros}>
              Exportar Excel
            </Button>
            <Button icon={<Plus className="size-4" />} onClick={() => setRegistrando(true)}>
              Registrar transacción
            </Button>
          </>
        }
      />

      <Card className="mb-4 p-4">
        <div className="flex flex-wrap items-end gap-3">
          <Field label="Usuario" className="w-full sm:w-56">
            {(props) => (
              <Select {...props} value={filtros.usuarioId ?? ''} onChange={(e) => actualizar({ usuarioId: Number(e.target.value) || undefined })}>
                <option value="">Todos los usuarios</option>
                {usuarios.map((u) => (
                  <option key={u.id} value={u.id}>
                    {u.nombre}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Field label="Desde" className="w-full sm:w-40">
            {(props) => <Input {...props} type="date" value={filtros.desde ?? ''} onChange={(e) => actualizar({ desde: e.target.value || undefined })} />}
          </Field>
          <Field label="Hasta" className="w-full sm:w-40">
            {(props) => <Input {...props} type="date" value={filtros.hasta ?? ''} onChange={(e) => actualizar({ hasta: e.target.value || undefined })} />}
          </Field>
          <SegmentedControl<TipoTransaccion | 'Todos'>
            label="Tipo de transacción"
            value={filtros.tipo ?? 'Todos'}
            onChange={cambiarTipo}
            options={[
              { value: 'Todos', label: 'Todos' },
              { value: 'Ingreso', label: 'Ingresos' },
              { value: 'Egreso', label: 'Egresos' },
            ]}
          />
          <div className="flex flex-wrap gap-1">
            <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.esteMes())}>
              Este mes
            </Button>
            <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.mesAnterior())}>
              Mes anterior
            </Button>
            <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.ultimosDias(90))}>
              90 días
            </Button>
          </div>
          <div className="ml-auto flex gap-2">
            <Button size="sm" variant="secondary" icon={<SlidersHorizontal className="size-4" />} onClick={() => setMasFiltros((v) => !v)} aria-expanded={masFiltros}>
              Más filtros{filtrosAvanzadosActivos > 0 && ` (${filtrosAvanzadosActivos})`}
            </Button>
            <Button size="sm" variant="ghost" icon={<RotateCcw className="size-4" />} onClick={limpiar}>
              Limpiar
            </Button>
          </div>
        </div>

        {masFiltros && (
          <div className="mt-4 grid gap-3 border-t border-border pt-4 sm:grid-cols-2 lg:grid-cols-4">
            <Field label={filtros.tipo === 'Ingreso' ? 'Tipo de ingreso' : 'Tipo de egreso'} hint={!filtros.tipo ? 'Seleccione Ingresos o Egresos.' : undefined}>
              {(props) => (
                <Select {...props} disabled={!filtros.tipo} value={filtros.tipoConceptoId ?? ''} onChange={(e) => actualizar({ tipoConceptoId: Number(e.target.value) || undefined })}>
                  <option value="">Todos</option>
                  {tiposConcepto?.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.descripcion}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
            <Field label="Concepto">
              {(props) => (
                <Select {...props} disabled={!filtros.tipo} value={filtros.conceptoId ?? ''} onChange={(e) => actualizar({ conceptoId: Number(e.target.value) || undefined })}>
                  <option value="">Todos</option>
                  {conceptos?.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.descripcion}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
            <Field label="Renglón de egreso">
              {(props) => (
                <Select
                  {...props}
                  disabled={filtros.tipo === 'Ingreso'}
                  value={filtros.renglonEgresoId ?? ''}
                  onChange={(e) => actualizar({ renglonEgresoId: Number(e.target.value) || undefined })}
                >
                  <option value="">Todos</option>
                  {renglones.data?.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.descripcion}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
            <Field label="Tipo de pago">
              {(props) => (
                <Select {...props} value={filtros.tipoPagoId ?? ''} onChange={(e) => actualizar({ tipoPagoId: Number(e.target.value) || undefined })}>
                  <option value="">Todos</option>
                  {tiposPago.data?.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.descripcion}
                    </option>
                  ))}
                </Select>
              )}
            </Field>
            <Field label="Estado">
              {(props) => (
                <Select {...props} value={filtros.estado ?? ''} onChange={(e) => actualizar({ estado: (e.target.value || undefined) as EstadoTransaccion | undefined })}>
                  <option value="">Todos</option>
                  <option value="Activa">Activas</option>
                  <option value="Anulada">Anuladas</option>
                </Select>
              )}
            </Field>
            <Field label="Monto mínimo">
              {(props) => (
                <Input {...props} type="number" min={0} step="0.01" value={filtros.montoMinimo ?? ''} onChange={(e) => actualizar({ montoMinimo: e.target.value === '' ? undefined : Number(e.target.value) })} />
              )}
            </Field>
            <Field label="Monto máximo">
              {(props) => (
                <Input {...props} type="number" min={0} step="0.01" value={filtros.montoMaximo ?? ''} onChange={(e) => actualizar({ montoMaximo: e.target.value === '' ? undefined : Number(e.target.value) })} />
              )}
            </Field>
            <Field label="Comentario contiene">
              {(props) => <Input {...props} value={filtros.buscar ?? ''} onChange={(e) => actualizar({ buscar: e.target.value || undefined })} />}
            </Field>
          </div>
        )}
      </Card>

      <div className="mb-4 grid gap-3 sm:grid-cols-3">
        <Resumen etiqueta="Ingresos (activas)" valor={data?.totalIngresos} className="text-income" />
        <Resumen etiqueta="Egresos (activas)" valor={data?.totalEgresos} className="text-expense" />
        <Resumen etiqueta="Neto" valor={data ? data.totalIngresos - data.totalEgresos : undefined} />
      </div>

      <Card className={cn('transition-opacity', isFetching && !isLoading && 'opacity-70')}>
        <DataTable
          columns={columnas}
          rows={data?.items}
          rowKey={(t) => t.id}
          loading={isLoading}
          onRowClick={setDetalle}
          sort={orden}
          onSortChange={(nuevo) => {
            setOrden(nuevo)
            setPagina(1)
          }}
        />
        {data && <Pagination page={data.pagina} totalPages={data.totalPaginas} totalItems={data.totalRegistros} onPageChange={setPagina} />}
      </Card>

      {registrando && <TransaccionForm onClose={() => setRegistrando(false)} />}
      {editando && <TransaccionForm transaccion={editando} onClose={() => setEditando(undefined)} />}
      {detalle && (
        <DetalleTransaccion
          transaccion={detalle}
          onClose={() => setDetalle(undefined)}
          onEditar={(t) => {
            setDetalle(undefined)
            setEditando(t)
          }}
        />
      )}
      <ConfirmDialog
        open={Boolean(porAnular)}
        title="Anular transacción"
        message={
          porAnular && (
            <>
              Se anulará la transacción <strong className="text-fg">No. {porAnular.id}</strong> ({porAnular.concepto}, {formatMoneda(porAnular.monto)}). Dejará de contar en los totales y no se puede
              revertir.
            </>
          )
        }
        confirmLabel="Anular"
        loading={anular.isPending}
        onConfirm={confirmarAnulacion}
        onClose={() => setPorAnular(undefined)}
      />
    </>
  )
}

function Resumen({ etiqueta, valor, className }: { etiqueta: string; valor?: number; className?: string }) {
  return (
    <Card className="px-4 py-3">
      <p className="text-xs font-medium text-fg-muted">{etiqueta}</p>
      <p className={cn('tabular text-lg font-semibold', className)}>{valor === undefined ? '—' : formatMoneda(valor)}</p>
    </Card>
  )
}

