import { Lock, ShieldCheck } from 'lucide-react'
import type { Rol } from '@/features/auth/types/auth.types'
import { Badge, EstadoBadge } from '@/shared/ui/Badge'
import { etiquetaRol } from '../api/users.api'

export function UserStatusBadge({ isActive, isLockedOut }: { isActive: boolean; isLockedOut: boolean }) {
  return (
    <div className="flex flex-wrap items-center gap-1.5">
      <EstadoBadge activo={isActive} />
      {isLockedOut && (
        <Badge tone="warning" icon={<Lock className="size-3" aria-hidden />}>
          Bloqueada
        </Badge>
      )}
    </div>
  )
}

export function RolBadge({ role }: { role: Rol }) {
  return (
    <Badge tone={role === 'Admin' ? 'primary' : 'neutral'} icon={role === 'Admin' ? <ShieldCheck className="size-3" aria-hidden /> : undefined}>
      {etiquetaRol[role]}
    </Badge>
  )
}
