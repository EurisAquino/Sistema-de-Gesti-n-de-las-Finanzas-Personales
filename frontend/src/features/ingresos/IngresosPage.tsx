import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Building2, Pencil, Plus, Search } from 'lucide-react'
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
import { ingresosQuery, useCambiarEstadoIngreso, useGuardarIngreso, type Ingreso } from './api'

const esquema = z.object({
  descripcion: z.string().trim().min(1, 'La descripción es obligatoria.').max(150, 'Máximo 150 caracteres.'),
  tipoIngresoId: z.number({ error: 'Seleccione el tipo de ingreso.' }).int().positive('Seleccione el tipo de ingreso.'),
  institucion: z.string().trim().min(1, 'Indique la institución, empleador o cliente.').max(150, 'Máximo 150 caracteres.'),
})
type Formulario = z.infer<typeof esquema>

export function IngresosPage() {
  const { esAdmin } = useAuth()
  const [buscar, setBuscar] = useState('')
  const [estado, setEstado] = useState<FiltroEstado>('todos')
  const [alcance, setAlcance] = useState<AlcanceCatalogo>('Todos')
  const [propietario, setPropietario] = useState<number>()
  const [tipoIngresoId, setTipoIngresoId] = useState<number>()
  const [editando, setEditando] = useState<Ingreso | 'nuevo' | null>(null)
  const buscarDiferido = useDebouncedValue(buscar)

  const tiposIngreso = useCatalogo('tipos-ingreso')
  const { data, isLoading } = useQuery(
    ingresosQuery({ buscar: buscarDiferido, activo: estadoAFiltro(estado), tipoIngresoId, alcance: alcanceAFiltro(alcance), propietarioUsuarioId: propietario }),
  )
  const cambiarEstado = useCambiarEstadoIngreso()

  const columnas: Column<Ingreso>[] = [
    { key: 'descripcion', header: 'Descripción', cell: (i) => <span className="font-medium">{i.descripcion}</span> },
    { key: 'tipo', header: 'Tipo de ingreso', cell: (i) => <Badge tone="primary">{i.tipoIngreso}</Badge> },
    {
      key: 'institucion',
      header: 'Institución / Empleador / Cliente',
      cell: (i) => (
        <span className="inline-flex items-center gap-1.5 text-fg-muted">
          <Building2 className="size-3.5" aria-hidden />
          {i.institucion}
        </span>
      ),
    },
    ...columnasAutoria<Ingreso>(esAdmin),
    { key: 'estado', header: 'Estado', cell: (i) => <EstadoBadge activo={i.activo} /> },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      cell: (i) => (
        <div className="flex items-center justify-end gap-2">
          <Switch
            checked={i.activo}
            label={!i.autoria.editable ? MENSAJE_SOLO_LECTURA : i.activo ? `Desactivar ${i.descripcion}` : `Activar ${i.descripcion}`}
            disabled={cambiarEstado.isPending || !i.autoria.editable}
            onChange={(activo) => cambiarEstado.mutate({ id: i.id, activo }, { onError: (error) => toast.error(mensajeDeError(error)) })}
          />
          <IconButton label={i.autoria.editable ? `Editar ${i.descripcion}` : MENSAJE_SOLO_LECTURA} disabled={!i.autoria.editable} onClick={() => setEditando(i)}>
            <Pencil className="size-4" />
          </IconButton>
        </div>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Ingresos"
        description="Fuentes de ingreso asociadas a una institución, empleador o cliente."
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setEditando('nuevo')}>
            Nuevo ingreso
          </Button>
        }
      />

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-border p-4">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
            <Input value={buscar} onChange={(e) => setBuscar(e.target.value)} placeholder="Buscar por descripción o institución…" className="pl-9" aria-label="Buscar" />
          </div>
          <Select aria-label="Tipo de ingreso" className="w-full sm:w-44" value={tipoIngresoId ?? ''} onChange={(e) => setTipoIngresoId(Number(e.target.value) || undefined)}>
            <option value="">Todos los tipos</option>
            {tiposIngreso.data?.map((t) => (
              <option key={t.id} value={t.id}>
                {t.descripcion}
              </option>
            ))}
          </Select>
          <FiltroAlcance alcance={alcance} onAlcanceChange={setAlcance} propietario={propietario} onPropietarioChange={setPropietario} />
          <SegmentedControl label="Filtrar por estado" value={estado} onChange={setEstado} options={opcionesEstado} />
        </div>
        <DataTable columns={columnas} rows={data} rowKey={(i) => i.id} loading={isLoading} />
      </Card>

      {editando && <IngresoForm ingreso={editando === 'nuevo' ? undefined : editando} onClose={() => setEditando(null)} />}
    </>
  )
}

function IngresoForm({ ingreso, onClose }: { ingreso?: Ingreso; onClose: () => void }) {
  const { esAdmin } = useAuth()
  const guardar = useGuardarIngreso()
  const tiposIngreso = useCatalogo('tipos-ingreso')
  // A un usuario la API ya le devuelve solo los tipos que puede usar; el administrador ve todos.
  const disponible = esAdmin ? visiblePara(ingreso ? ingreso.autoria.propietarioUsuarioId : null) : () => true

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: ingreso && { descripcion: ingreso.descripcion, tipoIngresoId: ingreso.tipoIngresoId, institucion: ingreso.institucion },
  })

  const onSubmit = handleSubmit((valores) =>
    guardar.mutate(
      { id: ingreso?.id, ...valores },
      {
        onSuccess: (guardado) => {
          toast.success(`Ingreso "${guardado.descripcion}" guardado.`)
          onClose()
        },
        onError: (error) => manejarErrorDeFormulario(error, setError, ['descripcion', 'tipoIngresoId', 'institucion']),
      },
    ),
  )

  return (
    <Modal
      open
      onClose={onClose}
      title={ingreso ? 'Editar ingreso' : 'Nuevo ingreso'}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="ingreso-form" loading={guardar.isPending}>
            Guardar
          </Button>
        </>
      }
    >
      <form id="ingreso-form" onSubmit={onSubmit} noValidate className="grid gap-4">
        <AvisoPropiedad esAdmin={esAdmin} autoria={ingreso?.autoria} />
        <Field label="Descripción" required error={errors.descripcion?.message}>
          {(props) => <Input {...props} {...register('descripcion')} placeholder="Ej: Salario Base Unapec" autoFocus />}
        </Field>
        <Field label="Tipo de ingreso" required error={errors.tipoIngresoId?.message}>
          {(props) => (
            <Select {...props} {...register('tipoIngresoId', { valueAsNumber: true })}>
              <option value="">Seleccione…</option>
              {opcionesActivas(tiposIngreso.data?.filter(disponible), ingreso?.tipoIngresoId).map((t) => (
                <option key={t.id} value={t.id}>
                  {t.descripcion}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Institución / Empleador / Cliente" required error={errors.institucion?.message}>
          {(props) => <Input {...props} {...register('institucion')} placeholder="Ej: UNAPEC" />}
        </Field>
      </form>
    </Modal>
  )
}
