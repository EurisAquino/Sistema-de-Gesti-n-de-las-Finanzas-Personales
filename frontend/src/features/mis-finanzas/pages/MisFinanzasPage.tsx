import { useState } from 'react'
import { ArrowDownLeft, ArrowUpRight, Ban, Pencil, Plus, RotateCcw } from 'lucide-react'
import { toast } from 'sonner'
import { AyudaRegistro } from '@/features/transacciones/AyudaRegistro'
import { DetalleTransaccion } from '@/features/transacciones/DetalleTransaccion'
import { LimiteEgresosCard } from '@/features/transacciones/LimiteEgresosCard'
import { TransaccionForm } from '@/features/transacciones/TransaccionForm'
import type { EstadoTransaccion, TipoTransaccion, Transaccion } from '@/features/transacciones/api'
import type { Usuario } from '@/features/usuarios/api'
import { mensajeDeError } from '@/shared/api/httpClient'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { cn } from '@/shared/lib/cn'
import { formatFecha, formatMoneda } from '@/shared/lib/format'
import { Badge } from '@/shared/ui/Badge'
import { Button, IconButton } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { DataTable, Pagination, type Column } from '@/shared/ui/DataTable'
import { Alert, EmptyState, PageHeader, Skeleton } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Select } from '@/shared/ui/Form'
import { ConfirmDialog } from '@/shared/ui/Modal'
import {
  esCuentaSinVincular,
  useAnularMiTransaccion,
  useMiLimiteEgresos,
  useMiResumen,
  useMiUsuarioFinanciero,
  useMisTransacciones,
  type FiltroMisTransacciones,
} from '../api/misFinanzas.api'
import { AvisoCuentaSinVincular } from '../components/AvisoCuentaSinVincular'

const TAMANO_PAGINA = 15

/** Finanzas de la cuenta de la sesión: consulta, registro y anulación de sus propias transacciones. */
export function MisFinanzasPage() {
  const { data: usuario, isLoading, error } = useMiUsuarioFinanciero()

  if (isLoading) return <Skeleton className="h-96 w-full" />

  if (esCuentaSinVincular(error)) {
    return (
      <>
        <PageHeader title="Mis finanzas" />
        <AvisoCuentaSinVincular error={error} />
      </>
    )
  }

  if (!usuario) return <Alert tone="danger">{mensajeDeError(error)}</Alert>

  return <ContenidoMisFinanzas usuario={usuario} />
}

function ContenidoMisFinanzas({ usuario }: { usuario: Usuario }) {
  const limite = useMiLimiteEgresos()
  const resumen = useMiResumen()
  const anular = useAnularMiTransaccion()
  const [filtros, setFiltros] = useState<FiltroMisTransacciones>({})
  const [pagina, setPagina] = useState(1)
  const [detalle, setDetalle] = useState<Transaccion>()
  const [registrando, setRegistrando] = useState(false)
  const [editando, setEditando] = useState<Transaccion>()
  const [porAnular, setPorAnular] = useState<Transaccion>()
  const filtrosDiferidos = useDebouncedValue(filtros, 350)
  const { data, isLoading, isFetching, error } = useMisTransacciones({ ...filtrosDiferidos, pagina, tamanoPagina: TAMANO_PAGINA })

  const actualizar = (cambios: Partial<FiltroMisTransacciones>) => {
    setFiltros((actual) => ({ ...actual, ...cambios }))
    setPagina(1)
  }

  const confirmarAnulacion = () => {
    if (!porAnular) return
    anular.mutate(porAnular.id, {
      onSuccess: () => {
        toast.success(`Transacción No. ${porAnular.id} anulada.`)
        setPorAnular(undefined)
      },
      onError: (e) => {
        toast.error(mensajeDeError(e))
        setPorAnular(undefined)
      },
    })
  }

  const columnas: Column<Transaccion>[] = [
    { key: 'id', header: 'No.', cell: (t) => <span className="tabular text-fg-muted">#{t.id}</span> },
    { key: 'fecha', header: 'Fecha', cell: (t) => <span className="tabular whitespace-nowrap">{formatFecha(t.fechaTransaccion)}</span> },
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
    { key: 'pago', header: 'Pago', cell: (t) => t.tipoPago },
    {
      key: 'monto',
      header: 'Monto',
      align: 'right',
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
            {/* Un usuario financiero inactivo puede anular, pero no registrar ni editar (la API lo rechaza). */}
            {usuario.activo && (
              <IconButton
                label={`Editar transacción ${t.id}`}
                onClick={(event) => {
                  event.stopPropagation()
                  setEditando(t)
                }}
              >
                <Pencil className="size-4" />
              </IconButton>
            )}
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
        title="Mis finanzas"
        description={`${usuario.nombre} · día de corte ${usuario.diaCorte}.`}
        actionsHint={usuario.activo ? <AyudaRegistro /> : undefined}
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setRegistrando(true)} disabled={!usuario.activo} title={usuario.activo ? undefined : 'Su usuario financiero está inactivo.'}>
            Registrar transacción
          </Button>
        }
      />

      {!usuario.activo && (
        <div className="mb-4">
          <Alert tone="warning">Su usuario financiero está inactivo: puede consultar su historial, pero no registrar ni editar transacciones.</Alert>
        </div>
      )}

      <div className="mb-6 grid grid-cols-1 gap-4 lg:grid-cols-3">
        <LimiteEgresosCard estado={limite.data} loading={limite.isLoading} />
        <Card className="p-6 lg:col-span-2">
          <h2 className="text-lg font-semibold">Últimos meses</h2>
          {resumen.data ? (
            <>
              <p className="text-xs text-fg-muted">
                {formatFecha(resumen.data.desde)} – {formatFecha(resumen.data.hasta)} · {resumen.data.cantidadTransacciones} transacciones activas
              </p>
              <dl className="mt-5 grid gap-4 sm:grid-cols-3">
                <Indicador etiqueta="Ingresos" valor={resumen.data.totalIngresos} className="text-income" />
                <Indicador etiqueta="Egresos" valor={resumen.data.totalEgresos} className="text-expense" />
                <Indicador etiqueta="Balance" valor={resumen.data.balance} />
              </dl>
            </>
          ) : (
            <Skeleton className="mt-4 h-16 w-full" />
          )}
        </Card>
      </div>

      <Card className="mb-4 p-4">
        <div className="flex flex-wrap items-end gap-3">
          <Field label="Desde" className="w-full sm:w-40">
            {(props) => <Input {...props} type="date" value={filtros.desde ?? ''} onChange={(e) => actualizar({ desde: e.target.value || undefined })} />}
          </Field>
          <Field label="Hasta" className="w-full sm:w-40">
            {(props) => <Input {...props} type="date" value={filtros.hasta ?? ''} onChange={(e) => actualizar({ hasta: e.target.value || undefined })} />}
          </Field>
          <SegmentedControl<TipoTransaccion | 'Todos'>
            label="Tipo de transacción"
            value={filtros.tipo ?? 'Todos'}
            onChange={(tipo) => actualizar({ tipo: tipo === 'Todos' ? undefined : tipo })}
            options={[
              { value: 'Todos', label: 'Todos' },
              { value: 'Ingreso', label: 'Ingresos' },
              { value: 'Egreso', label: 'Egresos' },
            ]}
          />
          <Field label="Estado" className="w-full sm:w-36">
            {(props) => (
              <Select {...props} value={filtros.estado ?? ''} onChange={(e) => actualizar({ estado: (e.target.value || undefined) as EstadoTransaccion | undefined })}>
                <option value="">Todos</option>
                <option value="Activa">Activas</option>
                <option value="Anulada">Anuladas</option>
              </Select>
            )}
          </Field>
          <Button size="sm" variant="ghost" icon={<RotateCcw className="size-4" />} className="ml-auto" onClick={() => actualizar({ desde: undefined, hasta: undefined, tipo: undefined, estado: undefined })}>
            Limpiar
          </Button>
        </div>
      </Card>

      {error && (
        <div className="mb-4">
          <Alert tone="danger">{mensajeDeError(error)}</Alert>
        </div>
      )}

      <Card className={cn('transition-opacity', isFetching && !isLoading && 'opacity-70')}>
        <DataTable
          columns={columnas}
          rows={data?.items}
          rowKey={(t) => t.id}
          loading={isLoading}
          onRowClick={setDetalle}
          empty={<EmptyState title="Sin transacciones" description="No hay transacciones que coincidan con los filtros." />}
        />
        {data && <Pagination page={data.pagina} totalPages={data.totalPaginas} totalItems={data.totalRegistros} onPageChange={setPagina} />}
      </Card>

      {registrando && <TransaccionForm usuarioPropio={usuario} onClose={() => setRegistrando(false)} />}
      {editando && <TransaccionForm usuarioPropio={usuario} transaccion={editando} onClose={() => setEditando(undefined)} />}
      {detalle && (
        <DetalleTransaccion
          transaccion={detalle}
          onClose={() => setDetalle(undefined)}
          onEditar={
            usuario.activo
              ? (t) => {
                  setDetalle(undefined)
                  setEditando(t)
                }
              : undefined
          }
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

function Indicador({ etiqueta, valor, className }: { etiqueta: string; valor: number; className?: string }) {
  return (
    <div>
      <dt className="text-xs font-medium text-fg-muted">{etiqueta}</dt>
      <dd className={cn('tabular text-xl font-semibold', className)}>{formatMoneda(valor)}</dd>
    </div>
  )
}
