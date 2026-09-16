import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Plus, Search, UserPlus } from 'lucide-react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { estadoAFiltro, opcionesEstado, type FiltroEstado } from '@/features/catalogos/CatalogoSimplePage'
import { useAuth } from '@/features/auth/hooks/useAuth'
import type { Rol } from '@/features/auth/types/auth.types'
import { mensajeDeError } from '@/shared/api/httpClient'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { Alert, EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { Input, Select } from '@/shared/ui/Form'
import { ConfirmDialog } from '@/shared/ui/Modal'
import { cuentasQuery, etiquetaRol, useCambiarEstadoCuenta } from '../api/users.api'
import { UserTable } from '../components/UserTable'
import type { Cuenta } from '../types/users.types'

export function UsersPage() {
  const { sesion } = useAuth()
  const [buscar, setBuscar] = useState('')
  const [estado, setEstado] = useState<FiltroEstado>('todos')
  const [rol, setRol] = useState<Rol | ''>('')
  const [porDesactivar, setPorDesactivar] = useState<Cuenta | null>(null)
  const buscarDiferido = useDebouncedValue(buscar)

  const { data, isLoading, error } = useQuery(cuentasQuery({ search: buscarDiferido, isActive: estadoAFiltro(estado), role: rol || undefined }))
  const cambiarEstado = useCambiarEstadoCuenta()

  const aplicarEstado = (cuenta: Cuenta, activo: boolean) =>
    cambiarEstado.mutate(
      { id: cuenta.id, activo },
      {
        onSuccess: () => {
          toast.success(activo ? `Cuenta "${cuenta.userName}" activada.` : `Cuenta "${cuenta.userName}" desactivada.`)
          setPorDesactivar(null)
        },
        onError: (e) => toast.error(mensajeDeError(e)),
      },
    )

  const nuevaCuenta = (
    <Link to="/admin/users/new">
      <Button icon={<Plus className="size-4" />}>Nueva cuenta</Button>
    </Link>
  )

  return (
    <>
      <PageHeader title="Cuentas de acceso" description="Personas que pueden iniciar sesión en el sistema, con su rol y estado." actions={nuevaCuenta} />

      {error && (
        <div className="mb-4">
          <Alert tone="danger">{mensajeDeError(error)}</Alert>
        </div>
      )}

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-border p-4">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
            <Input value={buscar} onChange={(e) => setBuscar(e.target.value)} placeholder="Buscar por nombre, usuario o correo…" className="pl-9" aria-label="Buscar" />
          </div>
          <Select value={rol} onChange={(e) => setRol(e.target.value as Rol | '')} className="w-44" aria-label="Filtrar por rol">
            <option value="">Todos los roles</option>
            {(Object.keys(etiquetaRol) as Rol[]).map((valor) => (
              <option key={valor} value={valor}>
                {etiquetaRol[valor]}
              </option>
            ))}
          </Select>
          <div className="flex items-center gap-2">
            <span className="sr-only">Estado</span>
            <SegmentedEstado estado={estado} onChange={setEstado} />
          </div>
        </div>

        <UserTable
          cuentas={data}
          loading={isLoading}
          sesionId={sesion?.id}
          cambiandoEstado={cambiarEstado.isPending}
          onCambiarEstado={(cuenta, activo) => (activo ? aplicarEstado(cuenta, true) : setPorDesactivar(cuenta))}
          empty={<EmptyState icon={<UserPlus className="size-6" />} title="Sin cuentas" description="No hay cuentas que coincidan con los filtros." action={nuevaCuenta} />}
        />
      </Card>

      <ConfirmDialog
        open={porDesactivar !== null}
        title="Desactivar cuenta"
        message={
          <>
            <strong className="text-fg">@{porDesactivar?.userName}</strong> no podrá iniciar sesión y sus sesiones abiertas se cerrarán. Se conservan su
            historial y su auditoría.
          </>
        }
        confirmLabel="Desactivar"
        loading={cambiarEstado.isPending}
        onConfirm={() => porDesactivar && aplicarEstado(porDesactivar, false)}
        onClose={() => setPorDesactivar(null)}
      />
    </>
  )
}

function SegmentedEstado({ estado, onChange }: { estado: FiltroEstado; onChange: (estado: FiltroEstado) => void }) {
  return (
    <div role="radiogroup" aria-label="Filtrar por estado" className="inline-flex rounded-xl border border-border bg-surface-muted p-1">
      {opcionesEstado.map((opcion) => (
        <button
          key={opcion.value}
          type="button"
          role="radio"
          aria-checked={estado === opcion.value}
          onClick={() => onChange(opcion.value)}
          className={
            estado === opcion.value
              ? 'cursor-pointer rounded-lg bg-surface px-3 py-1.5 text-sm font-medium text-fg shadow-sm'
              : 'cursor-pointer rounded-lg px-3 py-1.5 text-sm font-medium text-fg-muted hover:text-fg'
          }
        >
          {opcion.label}
        </button>
      ))}
    </div>
  )
}
