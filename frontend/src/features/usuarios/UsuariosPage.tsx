import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { Link2, Pencil, Plus, Search, UserPlus } from 'lucide-react'
import { cuentasQuery } from '@/features/admin/users/api/users.api'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import { estadoAFiltro, opcionesEstado, type FiltroEstado } from '@/features/catalogos/CatalogoSimplePage'
import { mensajeDeError } from '@/shared/api/httpClient'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { formatDocumento, formatMoneda, iniciales } from '@/shared/lib/format'
import { Badge, EstadoBadge } from '@/shared/ui/Badge'
import { Button, IconButton } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { DataTable, type Column } from '@/shared/ui/DataTable'
import { EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Switch } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import { etiquetaTipoPersona, useCambiarEstadoUsuario, useGuardarUsuario, usuariosQuery, type TipoPersona, type Usuario } from './api'
import { VincularCuentaDialog } from './VincularCuentaDialog'

const esquema = z
  .object({
    nombre: z.string().trim().min(1, 'El nombre es obligatorio.').max(150, 'Máximo 150 caracteres.'),
    tipoPersona: z.enum(['Fisica', 'Juridica']),
    cedula: z.string().trim().regex(/^[\d\s-]+$/, 'Solo se permiten dígitos y guiones.'),
    limiteEgresos: z.number({ error: 'Ingrese el límite (0 si no desea límite).' }).min(0, 'El límite no puede ser negativo.'),
    diaCorte: z.number({ error: 'Indique el día de corte.' }).int('Debe ser un número entero.').min(1, 'Entre 1 y 31.').max(31, 'Entre 1 y 31.'),
  })
  .superRefine((valores, ctx) => {
    const digitos = valores.cedula.replace(/\D/g, '').length
    const esperado = valores.tipoPersona === 'Fisica' ? 11 : 9
    if (digitos !== esperado) {
      ctx.addIssue({
        code: 'custom',
        path: ['cedula'],
        message: valores.tipoPersona === 'Fisica' ? 'La cédula debe tener 11 dígitos.' : 'El RNC debe tener 9 dígitos.',
      })
    }
  })
type Formulario = z.infer<typeof esquema>

export function UsuariosPage() {
  const [buscar, setBuscar] = useState('')
  const [estado, setEstado] = useState<FiltroEstado>('todos')
  const [editando, setEditando] = useState<Usuario | 'nuevo' | null>(null)
  const buscarDiferido = useDebouncedValue(buscar)

  const [vinculando, setVinculando] = useState<Usuario | null>(null)
  const { data, isLoading } = useQuery(usuariosQuery({ buscar: buscarDiferido, activo: estadoAFiltro(estado) }))
  const { data: todos } = useQuery(usuariosQuery())
  const { data: cuentas } = useQuery(cuentasQuery({}))
  const cambiarEstado = useCambiarEstadoUsuario()
  const nombreCuenta = (cuentaId: string) => cuentas?.find((c) => c.id === cuentaId)?.userName

  const columnas: Column<Usuario>[] = [
    {
      key: 'nombre',
      header: 'Usuario',
      cell: (u) => (
        <div className="flex items-center gap-3">
          <span className="flex size-9 shrink-0 items-center justify-center rounded-full bg-primary-soft text-xs font-semibold text-primary">{iniciales(u.nombre)}</span>
          <div className="min-w-0">
            <p className="truncate font-medium">{u.nombre}</p>
            <p className="tabular text-xs text-fg-muted">{formatDocumento(u.cedula)}</p>
          </div>
        </div>
      ),
    },
    { key: 'tipo', header: 'Tipo persona', cell: (u) => <Badge tone={u.tipoPersona === 'Fisica' ? 'info' : 'primary'}>{etiquetaTipoPersona[u.tipoPersona]}</Badge> },
    {
      key: 'limite',
      header: 'Límite de egresos',
      align: 'right',
      cell: (u) => (u.limiteEgresos > 0 ? <span className="tabular">{formatMoneda(u.limiteEgresos)}</span> : <span className="text-fg-subtle">Sin límite</span>),
    },
    { key: 'corte', header: 'Día de corte', align: 'center', cell: (u) => <span className="tabular">{u.diaCorte}</span> },
    {
      key: 'cuenta',
      header: 'Cuenta de acceso',
      cell: (u) =>
        u.cuentaId ? (
          <Badge tone="primary">@{nombreCuenta(u.cuentaId) ?? 'cuenta no disponible'}</Badge>
        ) : (
          <span className="text-fg-subtle">Sin vincular</span>
        ),
    },
    { key: 'estado', header: 'Estado', cell: (u) => <EstadoBadge activo={u.activo} /> },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      cell: (u) => (
        <div className="flex items-center justify-end gap-2">
          <Switch
            checked={u.activo}
            label={u.activo ? `Desactivar ${u.nombre}` : `Activar ${u.nombre}`}
            disabled={cambiarEstado.isPending}
            onChange={(activo) => cambiarEstado.mutate({ id: u.id, activo }, { onError: (error) => toast.error(mensajeDeError(error)) })}
          />
          <IconButton label={`Cuenta de acceso de ${u.nombre}`} onClick={() => setVinculando(u)}>
            <Link2 className="size-4" />
          </IconButton>
          <IconButton label={`Editar ${u.nombre}`} onClick={() => setEditando(u)}>
            <Pencil className="size-4" />
          </IconButton>
        </div>
      ),
    },
  ]

  return (
    <>
      <PageHeader
        title="Usuarios"
        description="Personas o empresas cuyas finanzas se gestionan, con su límite mensual de egresos y fecha de corte."
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setEditando('nuevo')}>
            Nuevo usuario
          </Button>
        }
      />

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-border p-4">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
            <Input value={buscar} onChange={(e) => setBuscar(e.target.value)} placeholder="Buscar por nombre o documento…" className="pl-9" aria-label="Buscar" />
          </div>
          <SegmentedControl label="Filtrar por estado" value={estado} onChange={setEstado} options={opcionesEstado} />
        </div>
        <DataTable
          columns={columnas}
          rows={data}
          rowKey={(u) => u.id}
          loading={isLoading}
          empty={
            <EmptyState
              icon={<UserPlus className="size-6" />}
              title="Aún no hay usuarios"
              description="Cree un usuario para empezar a registrar transacciones."
              action={
                <Button size="sm" icon={<Plus className="size-4" />} onClick={() => setEditando('nuevo')}>
                  Nuevo usuario
                </Button>
              }
            />
          }
        />
      </Card>

      {editando && <UsuarioForm usuario={editando === 'nuevo' ? undefined : editando} onClose={() => setEditando(null)} />}
      {vinculando && <VincularCuentaDialog usuario={vinculando} usuarios={todos ?? []} onClose={() => setVinculando(null)} />}
    </>
  )
}

function UsuarioForm({ usuario, onClose }: { usuario?: Usuario; onClose: () => void }) {
  const guardar = useGuardarUsuario()
  const {
    register,
    handleSubmit,
    setError,
    watch,
    setValue,
    formState: { errors },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: usuario
      ? { ...usuario, cedula: formatDocumento(usuario.cedula) }
      : { tipoPersona: 'Fisica', limiteEgresos: 0, diaCorte: 31, nombre: '', cedula: '' },
  })
  const tipoPersona = watch('tipoPersona')

  const onSubmit = handleSubmit((valores) =>
    guardar.mutate(
      { id: usuario?.id, ...valores },
      {
        onSuccess: (guardado) => {
          toast.success(`Usuario "${guardado.nombre}" guardado.`)
          onClose()
        },
        onError: (error) => manejarErrorDeFormulario(error, setError, ['nombre', 'cedula', 'tipoPersona', 'limiteEgresos', 'diaCorte']),
      },
    ),
  )

  return (
    <Modal
      open
      onClose={onClose}
      title={usuario ? 'Editar usuario' : 'Nuevo usuario'}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="usuario-form" loading={guardar.isPending}>
            Guardar
          </Button>
        </>
      }
    >
      <form id="usuario-form" onSubmit={onSubmit} noValidate className="grid gap-4 sm:grid-cols-2">
        <div className="flex flex-col gap-1.5 sm:col-span-2">
          <span className="text-sm font-medium">Tipo de persona</span>
          <SegmentedControl<TipoPersona>
            label="Tipo de persona"
            value={tipoPersona}
            onChange={(valor) => setValue('tipoPersona', valor, { shouldValidate: Boolean(errors.cedula) })}
            options={[
              { value: 'Fisica', label: 'Física' },
              { value: 'Juridica', label: 'Jurídica' },
            ]}
            className="w-full sm:w-72"
          />
        </div>
        <Field label={tipoPersona === 'Fisica' ? 'Nombre completo' : 'Razón social'} required error={errors.nombre?.message} className="sm:col-span-2">
          {(props) => <Input {...props} {...register('nombre')} autoFocus />}
        </Field>
        <Field label={tipoPersona === 'Fisica' ? 'Cédula' : 'RNC'} required error={errors.cedula?.message}>
          {(props) => <Input {...props} {...register('cedula')} inputMode="numeric" placeholder={tipoPersona === 'Fisica' ? '001-1234567-8' : '1-01-12345-6'} />}
        </Field>
        <Field label="Día de corte" required error={errors.diaCorte?.message} hint="Día del mes en que cierra su período.">
          {(props) => <Input {...props} {...register('diaCorte', { valueAsNumber: true })} type="number" min={1} max={31} />}
        </Field>
        <Field
          label="Límite mensual de egresos (RD$)"
          required
          error={errors.limiteEgresos?.message}
          hint="Se mostrará una advertencia al superarlo. Use 0 para no aplicar límite."
          className="sm:col-span-2"
        >
          {(props) => <Input {...props} {...register('limiteEgresos', { valueAsNumber: true })} type="number" min={0} step="0.01" />}
        </Field>
      </form>
    </Modal>
  )
}
