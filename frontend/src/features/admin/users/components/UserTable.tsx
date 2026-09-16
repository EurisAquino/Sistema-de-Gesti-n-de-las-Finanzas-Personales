import type { ReactNode } from 'react'
import { Pencil } from 'lucide-react'
import { useNavigate } from 'react-router'
import { nombreCompleto } from '@/features/auth/session'
import { formatFechaHora, iniciales } from '@/shared/lib/format'
import { IconButton } from '@/shared/ui/Button'
import { DataTable, type Column } from '@/shared/ui/DataTable'
import { Switch } from '@/shared/ui/Form'
import type { Cuenta } from '../types/users.types'
import { RolBadge, UserStatusBadge } from './UserStatusBadge'

interface UserTableProps {
  cuentas: Cuenta[] | undefined
  loading: boolean
  /** Cuenta de la sesión actual: no puede desactivarse a sí misma (la API también lo impide). */
  sesionId: string | undefined
  cambiandoEstado: boolean
  onCambiarEstado: (cuenta: Cuenta, activo: boolean) => void
  empty: ReactNode
}

export function UserTable({ cuentas, loading, sesionId, cambiandoEstado, onCambiarEstado, empty }: UserTableProps) {
  const navigate = useNavigate()

  const columnas: Column<Cuenta>[] = [
    {
      key: 'cuenta',
      header: 'Cuenta',
      cell: (c) => (
        <div className="flex items-center gap-3">
          <span className="flex size-9 shrink-0 items-center justify-center rounded-full bg-primary-soft text-xs font-semibold text-primary" aria-hidden>
            {iniciales(nombreCompleto(c))}
          </span>
          <div className="min-w-0">
            <p className="truncate font-medium">
              {nombreCompleto(c)}
              {c.id === sesionId && <span className="ml-1.5 text-xs font-normal text-fg-subtle">(usted)</span>}
            </p>
            <p className="truncate text-xs text-fg-muted">
              @{c.userName} · {c.email}
            </p>
          </div>
        </div>
      ),
    },
    { key: 'rol', header: 'Rol', cell: (c) => <RolBadge role={c.role} /> },
    { key: 'estado', header: 'Estado', cell: (c) => <UserStatusBadge isActive={c.isActive} isLockedOut={c.isLockedOut} /> },
    { key: 'creada', header: 'Creada', cell: (c) => <span className="text-fg-muted">{formatFechaHora(c.createdAt)}</span> },
    {
      key: 'acciones',
      header: <span className="sr-only">Acciones</span>,
      align: 'right',
      cell: (c) => (
        <div className="flex items-center justify-end gap-2" onClick={(e) => e.stopPropagation()}>
          <Switch
            checked={c.isActive}
            label={c.id === sesionId ? 'No puede desactivar su propia cuenta' : c.isActive ? `Desactivar ${c.userName}` : `Activar ${c.userName}`}
            disabled={cambiandoEstado || c.id === sesionId}
            onChange={(activo) => onCambiarEstado(c, activo)}
          />
          <IconButton label={`Editar ${c.userName}`} onClick={() => navigate(`/admin/users/${c.id}/edit`)}>
            <Pencil className="size-4" />
          </IconButton>
        </div>
      ),
    },
  ]

  return <DataTable columns={columnas} rows={cuentas} rowKey={(c) => c.id} loading={loading} onRowClick={(c) => navigate(`/admin/users/${c.id}`)} empty={empty} />
}
