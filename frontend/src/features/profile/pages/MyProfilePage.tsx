import type { ReactNode } from 'react'
import { AtSign, CalendarClock, Mail, Phone, UserRound } from 'lucide-react'
import { nombreCompleto } from '@/features/auth/session'
import { RolBadge } from '@/features/admin/users/components/UserStatusBadge'
import { mensajeDeError } from '@/shared/api/httpClient'
import { formatFechaHora, iniciales } from '@/shared/lib/format'
import { Card } from '@/shared/ui/Card'
import { Alert, PageHeader, Skeleton } from '@/shared/ui/Feedback'
import { useMiPerfil } from '../api/profile.api'

export function MyProfilePage() {
  const { data: perfil, isLoading, error } = useMiPerfil()

  return (
    <>
      <PageHeader title="Mi perfil" description="Datos de su cuenta de acceso." />

      {isLoading && <Skeleton className="h-64 w-full max-w-3xl" />}
      {error && <Alert tone="danger">{mensajeDeError(error)}</Alert>}

      {perfil && (
        <div className="max-w-3xl space-y-4">
          <Card className="p-6">
            <div className="flex flex-wrap items-center gap-4">
              <span className="flex size-14 items-center justify-center rounded-full bg-primary-soft text-lg font-semibold text-primary" aria-hidden>
                {iniciales(nombreCompleto(perfil))}
              </span>
              <div className="min-w-0">
                <p className="text-lg font-semibold">{nombreCompleto(perfil)}</p>
                <div className="mt-1 flex flex-wrap gap-1.5">
                  {perfil.roles.map((rol) => (
                    <RolBadge key={rol} role={rol} />
                  ))}
                </div>
              </div>
            </div>

            <dl className="mt-6 grid gap-4 sm:grid-cols-2">
              <Dato icon={<AtSign className="size-4" />} label="Nombre de usuario" value={perfil.userName} />
              <Dato icon={<Mail className="size-4" />} label="Correo electrónico" value={perfil.email} />
              <Dato icon={<Phone className="size-4" />} label="Teléfono" value={perfil.phone ?? 'No registrado'} />
              <Dato icon={<UserRound className="size-4" />} label="Nombre completo" value={nombreCompleto(perfil)} />
              <Dato icon={<CalendarClock className="size-4" />} label="Cuenta creada" value={formatFechaHora(perfil.createdAt)} />
              <Dato icon={<CalendarClock className="size-4" />} label="Última actualización" value={formatFechaHora(perfil.updatedAt)} />
            </dl>
          </Card>

          <Alert tone="info">Su nombre de usuario, correo y contraseña solo pueden ser modificados por un administrador.</Alert>
        </div>
      )}
    </>
  )
}

function Dato({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  return (
    <div className="flex gap-3 rounded-xl bg-surface-muted/60 px-4 py-3">
      <span className="mt-0.5 text-fg-subtle" aria-hidden>
        {icon}
      </span>
      <div className="min-w-0">
        <dt className="text-xs text-fg-muted">{label}</dt>
        <dd className="truncate text-sm font-medium">{value}</dd>
      </div>
    </div>
  )
}
