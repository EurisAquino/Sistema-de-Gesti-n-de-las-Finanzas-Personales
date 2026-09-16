import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Pencil, Plus, Search } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { mensajeDeError } from '@/shared/api/httpClient'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { EstadoBadge } from '@/shared/ui/Badge'
import { Button, IconButton } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { DataTable, type Column } from '@/shared/ui/DataTable'
import { EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Switch } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import { catalogoQuery, useCambiarEstadoCatalogo, useGuardarCatalogo, type AlcanceCatalogo, type CatalogoSimple, type RutaCatalogo } from './api'
import { AvisoPropiedad, columnasAutoria, FiltroAlcance, MENSAJE_SOLO_LECTURA } from './AutoriaCatalogo'

export interface CatalogoConfig {
  ruta: RutaCatalogo
  titulo: string
  singular: string
  descripcion: string
  ejemplo: string
}

export type FiltroEstado = 'todos' | 'activos' | 'inactivos'

export const opcionesEstado: { value: FiltroEstado; label: string }[] = [
  { value: 'todos', label: 'Todos' },
  { value: 'activos', label: 'Activos' },
  { value: 'inactivos', label: 'Inactivos' },
]

export const estadoAFiltro = (estado: FiltroEstado) => (estado === 'todos' ? undefined : estado === 'activos')

export const alcanceAFiltro = (alcance: AlcanceCatalogo) => (alcance === 'Todos' ? undefined : alcance)

const esquema = z.object({
  descripcion: z.string().trim().min(1, 'La descripción es obligatoria.').max(100, 'Máximo 100 caracteres.'),
})
type Formulario = z.infer<typeof esquema>

export function CatalogoSimplePage({ config }: { config: CatalogoConfig }) {
  const { esAdmin } = useAuth()
  const [buscar, setBuscar] = useState('')
  const [estado, setEstado] = useState<FiltroEstado>('todos')
  const [alcance, setAlcance] = useState<AlcanceCatalogo>('Todos')
  const [propietario, setPropietario] = useState<number>()
  const [editando, setEditando] = useState<CatalogoSimple | 'nuevo' | null>(null)
  const buscarDiferido = useDebouncedValue(buscar)

  const { data, isLoading } = useQuery(
    catalogoQuery(config.ruta, { buscar: buscarDiferido, activo: estadoAFiltro(estado), alcance: alcanceAFiltro(alcance), propietarioUsuarioId: propietario }),
  )
  const cambiarEstado = useCambiarEstadoCatalogo(config.ruta)

  const columnas: Column<CatalogoSimple>[] = [
    { key: 'id', header: 'ID', cell: (item) => <span className="tabular text-fg-subtle">#{item.id}</span>, className: 'w-20' },
    { key: 'descripcion', header: 'Descripción', cell: (item) => <span className="font-medium">{item.descripcion}</span> },
    ...columnasAutoria<CatalogoSimple>(esAdmin),
    { key: 'estado', header: 'Estado', cell: (item) => <EstadoBadge activo={item.activo} />, className: 'w-32' },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      className: 'w-32',
      cell: (item) => (
        <div className="flex items-center justify-end gap-2">
          <Switch
            checked={item.activo}
            label={!item.autoria.editable ? MENSAJE_SOLO_LECTURA : item.activo ? `Desactivar ${item.descripcion}` : `Activar ${item.descripcion}`}
            disabled={cambiarEstado.isPending || !item.autoria.editable}
            onChange={(activo) =>
              cambiarEstado.mutate(
                { id: item.id, activo },
                {
                  onSuccess: () => toast.success(`${item.descripcion} ${activo ? 'activado' : 'desactivado'}.`),
                  onError: (error) => toast.error(mensajeDeError(error)),
                },
              )
            }
          />
          <IconButton label={item.autoria.editable ? `Editar ${item.descripcion}` : MENSAJE_SOLO_LECTURA} disabled={!item.autoria.editable} onClick={() => setEditando(item)}>
            <Pencil className="size-4" />
          </IconButton>
        </div>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title={config.titulo}
        description={config.descripcion}
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setEditando('nuevo')}>
            Nuevo {config.singular}
          </Button>
        }
      />

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-border p-4">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
            <Input value={buscar} onChange={(e) => setBuscar(e.target.value)} placeholder="Buscar por descripción…" className="pl-9" aria-label="Buscar" />
          </div>
          <FiltroAlcance alcance={alcance} onAlcanceChange={setAlcance} propietario={propietario} onPropietarioChange={setPropietario} />
          <SegmentedControl label="Filtrar por estado" value={estado} onChange={setEstado} options={opcionesEstado} />
        </div>

        <DataTable
          columns={columnas}
          rows={data}
          rowKey={(item) => item.id}
          loading={isLoading}
          empty={
            <EmptyState
              title={`No hay ${config.titulo.toLowerCase()}`}
              description={`Registre el primero, por ejemplo: ${config.ejemplo}.`}
              action={
                <Button size="sm" icon={<Plus className="size-4" />} onClick={() => setEditando('nuevo')}>
                  Nuevo {config.singular}
                </Button>
              }
            />
          }
        />
      </Card>

      {editando && <CatalogoSimpleForm config={config} item={editando === 'nuevo' ? undefined : editando} onClose={() => setEditando(null)} />}
    </>
  )
}

function CatalogoSimpleForm({ config, item, onClose }: { config: CatalogoConfig; item?: CatalogoSimple; onClose: () => void }) {
  const { esAdmin } = useAuth()
  const guardar = useGuardarCatalogo(config.ruta)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<Formulario>({ resolver: zodResolver(esquema), defaultValues: { descripcion: item?.descripcion ?? '' } })

  const onSubmit = handleSubmit((valores) =>
    guardar.mutate(
      { id: item?.id, ...valores },
      {
        onSuccess: (guardado) => {
          toast.success(`${guardado.descripcion} ${item ? 'actualizado' : 'creado'} correctamente.`)
          onClose()
        },
        onError: (error) => manejarErrorDeFormulario(error, setError, ['descripcion']),
      },
    ),
  )

  return (
    <Modal
      open
      onClose={onClose}
      size="sm"
      title={item ? `Editar ${config.singular}` : `Nuevo ${config.singular}`}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="catalogo-form" loading={guardar.isPending}>
            Guardar
          </Button>
        </>
      }
    >
      <form id="catalogo-form" onSubmit={onSubmit} noValidate className="grid gap-4">
        <AvisoPropiedad esAdmin={esAdmin} autoria={item?.autoria} />
        <Field label="Descripción" required error={errors.descripcion?.message}>
          {(props) => <Input {...props} {...register('descripcion')} placeholder={`Ej: ${config.ejemplo}`} autoFocus />}
        </Field>
      </form>
    </Modal>
  )
}
