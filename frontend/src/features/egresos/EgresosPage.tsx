import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Pencil, Plus, Search } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { opcionesActivas, useCatalogo, visiblePara, type AlcanceCatalogo } from '@/features/catalogos/api'
import { AvisoPropiedad, columnasAutoria, FiltroAlcance, MENSAJE_SOLO_LECTURA } from '@/features/catalogos/AutoriaCatalogo'
import { alcanceAFiltro, estadoAFiltro, opcionesEstado, type FiltroEstado } from '@/features/catalogos/CatalogoSimplePage'
import { mensajeDeError } from '@/shared/api/httpClient'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { Badge, EstadoBadge } from '@/shared/ui/Badge'
import { Button, IconButton } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { DataTable, type Column } from '@/shared/ui/DataTable'
import { PageHeader } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Select, Switch } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import { egresosQuery, useCambiarEstadoEgreso, useGuardarEgreso, type Egreso } from './api'

const idRequerido = (mensaje: string) => z.number({ error: mensaje }).int().positive(mensaje)

const esquema = z.object({
  descripcion: z.string().trim().min(1, 'La descripción es obligatoria.').max(150, 'Máximo 150 caracteres.'),
  tipoEgresoId: idRequerido('Seleccione el tipo de egreso.'),
  renglonEgresoId: idRequerido('Seleccione el renglón.'),
  tipoPagoDefectoId: idRequerido('Seleccione el tipo de pago por defecto.'),
})
type Formulario = z.infer<typeof esquema>

export function EgresosPage() {
  const { esAdmin } = useAuth()
  const [buscar, setBuscar] = useState('')
  const [estado, setEstado] = useState<FiltroEstado>('todos')
  const [alcance, setAlcance] = useState<AlcanceCatalogo>('Todos')
  const [propietario, setPropietario] = useState<number>()
  const [tipoEgresoId, setTipoEgresoId] = useState<number>()
  const [renglonEgresoId, setRenglonEgresoId] = useState<number>()
  const [editando, setEditando] = useState<Egreso | 'nuevo' | null>(null)
  const buscarDiferido = useDebouncedValue(buscar)

  const tiposEgreso = useCatalogo('tipos-egreso')
  const renglones = useCatalogo('renglones-egreso')
  const { data, isLoading } = useQuery(
    egresosQuery({
      buscar: buscarDiferido,
      activo: estadoAFiltro(estado),
      tipoEgresoId,
      renglonEgresoId,
      alcance: alcanceAFiltro(alcance),
      propietarioUsuarioId: propietario,
    }),
  )
  const cambiarEstado = useCambiarEstadoEgreso()

  const columnas: Column<Egreso>[] = [
    { key: 'descripcion', header: 'Descripción', cell: (e) => <span className="font-medium">{e.descripcion}</span> },
    { key: 'tipo', header: 'Tipo de egreso', cell: (e) => <Badge tone="info">{e.tipoEgreso}</Badge> },
    { key: 'renglon', header: 'Renglón', cell: (e) => e.renglonEgreso },
    { key: 'pago', header: 'Pago por defecto', cell: (e) => <span className="text-fg-muted">{e.tipoPagoDefecto}</span> },
    ...columnasAutoria<Egreso>(esAdmin),
    { key: 'estado', header: 'Estado', cell: (e) => <EstadoBadge activo={e.activo} /> },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      cell: (e) => (
        <div className="flex items-center justify-end gap-2">
          <Switch
            checked={e.activo}
            label={!e.autoria.editable ? MENSAJE_SOLO_LECTURA : e.activo ? `Desactivar ${e.descripcion}` : `Activar ${e.descripcion}`}
            disabled={cambiarEstado.isPending || !e.autoria.editable}
            onChange={(activo) => cambiarEstado.mutate({ id: e.id, activo }, { onError: (error) => toast.error(mensajeDeError(error)) })}
          />
          <IconButton label={e.autoria.editable ? `Editar ${e.descripcion}` : MENSAJE_SOLO_LECTURA} disabled={!e.autoria.editable} onClick={() => setEditando(e)}>
            <Pencil className="size-4" />
          </IconButton>
        </div>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Egresos"
        description="Conceptos de gasto que se usan al registrar transacciones (supermercado, combustible, etc.)."
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setEditando('nuevo')}>
            Nuevo egreso
          </Button>
        }
      />

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-border p-4">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
            <Input value={buscar} onChange={(e) => setBuscar(e.target.value)} placeholder="Buscar egreso…" className="pl-9" aria-label="Buscar" />
          </div>
          <Select aria-label="Tipo de egreso" className="w-full sm:w-44" value={tipoEgresoId ?? ''} onChange={(e) => setTipoEgresoId(Number(e.target.value) || undefined)}>
            <option value="">Todos los tipos</option>
            {tiposEgreso.data?.map((t) => (
              <option key={t.id} value={t.id}>
                {t.descripcion}
              </option>
            ))}
          </Select>
          <Select aria-label="Renglón" className="w-full sm:w-44" value={renglonEgresoId ?? ''} onChange={(e) => setRenglonEgresoId(Number(e.target.value) || undefined)}>
            <option value="">Todos los renglones</option>
            {renglones.data?.map((r) => (
              <option key={r.id} value={r.id}>
                {r.descripcion}
              </option>
            ))}
          </Select>
          <FiltroAlcance alcance={alcance} onAlcanceChange={setAlcance} propietario={propietario} onPropietarioChange={setPropietario} />
          <SegmentedControl label="Filtrar por estado" value={estado} onChange={setEstado} options={opcionesEstado} />
        </div>
        <DataTable columns={columnas} rows={data} rowKey={(e) => e.id} loading={isLoading} />
      </Card>

      {editando && <EgresoForm egreso={editando === 'nuevo' ? undefined : editando} onClose={() => setEditando(null)} />}
    </>
  )
}

function EgresoForm({ egreso, onClose }: { egreso?: Egreso; onClose: () => void }) {
  const { esAdmin } = useAuth()
  const guardar = useGuardarEgreso()
  const tiposEgreso = useCatalogo('tipos-egreso')
  const renglones = useCatalogo('renglones-egreso')
  const tiposPago = useCatalogo('tipos-pago')

  // Las referencias deben ser globales o del usuario propietario del egreso. A un usuario la API ya le devuelve solo
  // los catálogos que puede usar; el administrador ve todos y crea egresos globales.
  const disponible = esAdmin ? visiblePara(egreso ? egreso.autoria.propietarioUsuarioId : null) : () => true

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: egreso && {
      descripcion: egreso.descripcion,
      tipoEgresoId: egreso.tipoEgresoId,
      renglonEgresoId: egreso.renglonEgresoId,
      tipoPagoDefectoId: egreso.tipoPagoDefectoId,
    },
  })

  const onSubmit = handleSubmit((valores) =>
    guardar.mutate(
      { id: egreso?.id, ...valores },
      {
        onSuccess: (guardado) => {
          toast.success(`Egreso "${guardado.descripcion}" guardado.`)
          onClose()
        },
        onError: (error) => manejarErrorDeFormulario(error, setError, ['descripcion', 'tipoEgresoId', 'renglonEgresoId', 'tipoPagoDefectoId']),
      },
    ),
  )

  return (
    <Modal
      open
      onClose={onClose}
      title={egreso ? 'Editar egreso' : 'Nuevo egreso'}
      description="El tipo de pago por defecto se propone automáticamente al registrar la transacción."
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="egreso-form" loading={guardar.isPending}>
            Guardar
          </Button>
        </>
      }
    >
      <form id="egreso-form" onSubmit={onSubmit} noValidate className="grid gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <AvisoPropiedad esAdmin={esAdmin} autoria={egreso?.autoria} />
        </div>
        <Field label="Descripción" required error={errors.descripcion?.message} className="sm:col-span-2">
          {(props) => <Input {...props} {...register('descripcion')} placeholder="Ej: Compra supermercado" autoFocus />}
        </Field>
        <Field label="Tipo de egreso" required error={errors.tipoEgresoId?.message}>
          {(props) => (
            <Select {...props} {...register('tipoEgresoId', { valueAsNumber: true })}>
              <option value="">Seleccione…</option>
              {opcionesActivas(tiposEgreso.data?.filter(disponible), egreso?.tipoEgresoId).map((t) => (
                <option key={t.id} value={t.id}>
                  {t.descripcion}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Renglón" required error={errors.renglonEgresoId?.message}>
          {(props) => (
            <Select {...props} {...register('renglonEgresoId', { valueAsNumber: true })}>
              <option value="">Seleccione…</option>
              {opcionesActivas(renglones.data?.filter(disponible), egreso?.renglonEgresoId).map((r) => (
                <option key={r.id} value={r.id}>
                  {r.descripcion}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Tipo de pago por defecto" required error={errors.tipoPagoDefectoId?.message} className="sm:col-span-2">
          {(props) => (
            <Select {...props} {...register('tipoPagoDefectoId', { valueAsNumber: true })}>
              <option value="">Seleccione…</option>
              {opcionesActivas(tiposPago.data?.filter(disponible), egreso?.tipoPagoDefectoId).map((t) => (
                <option key={t.id} value={t.id}>
                  {t.descripcion}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </form>
    </Modal>
  )
}
