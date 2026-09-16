import { useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { KeyRound, Pencil, ShieldOff, Trash2, UserCheck } from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router'
import { toast } from 'sonner'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { nombreCompleto } from '@/features/auth/session'
import type { Rol } from '@/features/auth/types/auth.types'
import { mensajeDeError } from '@/shared/api/httpClient'
import { formatFechaHora } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Card, CardHeader } from '@/shared/ui/Card'
import { PageHeader, Skeleton } from '@/shared/ui/Feedback'
import { Select } from '@/shared/ui/Form'
import { ConfirmDialog } from '@/shared/ui/Modal'
import { cuentaQuery, etiquetaRol, useCambiarEstadoCuenta, useCambiarRol, useEliminarCuenta } from '../api/users.api'
import { CuentaNoDisponible, VolverA } from '../components/CuentaNavegacion'
import { ResetPasswordDialog } from '../components/ResetPasswordDialog'
import { RolBadge, UserStatusBadge } from '../components/UserStatusBadge'

type Dialogo = 'rol' | 'desactivar' | 'eliminar' | 'password' | null

export function UserDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const { sesion } = useAuth()
  const { data: cuenta, isLoading, error } = useQuery(cuentaQuery(id))
  const cambiarRol = useCambiarRol()
  const cambiarEstado = useCambiarEstadoCuenta()
  const eliminar = useEliminarCuenta()
  const [dialogo, setDialogo] = useState<Dialogo>(null)
  const [rolElegido, setRolElegido] = useState<Rol | null>(null)

  if (isLoading) return <Skeleton className="h-96 w-full" />
  if (!cuenta) return <CuentaNoDisponible error={error} />

  const esPropia = sesion?.id === cuenta.id
  const rolSeleccionado = rolElegido ?? cuenta.role
  const notificarError = (e: unknown) => toast.error(mensajeDeError(e))

  const confirmarRol = () =>
    cambiarRol.mutate(
      { id: cuenta.id, role: rolSeleccionado },
      {
        onSuccess: () => {
          toast.success(`Rol cambiado a ${etiquetaRol[rolSeleccionado]}. Las sesiones abiertas de la cuenta se cerraron.`)
          setRolElegido(null)
          setDialogo(null)
        },
        onError: (e) => {
          notificarError(e)
          setDialogo(null)
        },
      },
    )

  const aplicarEstado = (activo: boolean) =>
    cambiarEstado.mutate(
      { id: cuenta.id, activo },
      {
        onSuccess: () => {
          toast.success(activo ? 'Cuenta activada.' : 'Cuenta desactivada y sesiones cerradas.')
          setDialogo(null)
        },
        onError: (e) => {
          notificarError(e)
          setDialogo(null)
        },
      },
    )

  const confirmarEliminacion = () =>
    eliminar.mutate(cuenta.id, {
      onSuccess: () => {
        toast.success(`Cuenta "${cuenta.userName}" eliminada.`)
        navigate('/admin/users', { replace: true })
      },
      onError: (e) => {
        notificarError(e)
        setDialogo(null)
      },
    })

  return (
    <>
      <VolverA to="/admin/users">Cuentas de acceso</VolverA>
      <PageHeader
        title={nombreCompleto(cuenta)}
        description={`@${cuenta.userName}${esPropia ? ' · su cuenta' : ''}`}
        actions={
          <Link to={`/admin/users/${cuenta.id}/edit`}>
            <Button variant="secondary" icon={<Pencil className="size-4" />}>
              Editar datos
            </Button>
          </Link>
        }
      />

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="Datos de la cuenta" />
          <dl className="grid gap-4 p-5 sm:grid-cols-2">
            <Dato label="Nombre de usuario" value={cuenta.userName} />
            <Dato label="Correo electrónico" value={cuenta.email} />
            <Dato label="Teléfono" value={cuenta.phone ?? 'No registrado'} />
            <Dato label="Rol" value={<RolBadge role={cuenta.role} />} />
            <Dato label="Estado" value={<UserStatusBadge isActive={cuenta.isActive} isLockedOut={cuenta.isLockedOut} />} />
            <Dato label="Creada" value={formatFechaHora(cuenta.createdAt)} />
            <Dato label="Perfil actualizado" value={formatFechaHora(cuenta.updatedAt)} />
          </dl>
        </Card>

        <div className="space-y-6">
          <Card>
            <CardHeader title="Rol" description="Define a qué secciones puede acceder." />
            <div className="flex gap-2 p-5">
              <Select value={rolSeleccionado} onChange={(e) => setRolElegido(e.target.value as Rol)} aria-label="Rol de la cuenta">
                {(Object.keys(etiquetaRol) as Rol[]).map((valor) => (
                  <option key={valor} value={valor}>
                    {etiquetaRol[valor]}
                  </option>
                ))}
              </Select>
              <Button disabled={rolSeleccionado === cuenta.role} loading={cambiarRol.isPending} onClick={() => setDialogo('rol')}>
                Cambiar
              </Button>
            </div>
          </Card>

          <Card>
            <CardHeader title="Acceso" description={esPropia ? 'No puede desactivar su propia cuenta.' : undefined} />
            <div className="flex flex-col gap-2 p-5">
              {cuenta.isActive ? (
                <Button variant="secondary" icon={<ShieldOff className="size-4" />} disabled={esPropia} onClick={() => setDialogo('desactivar')}>
                  Desactivar cuenta
                </Button>
              ) : (
                <Button variant="secondary" icon={<UserCheck className="size-4" />} loading={cambiarEstado.isPending} onClick={() => aplicarEstado(true)}>
                  Activar cuenta
                </Button>
              )}
              <Button variant="secondary" icon={<KeyRound className="size-4" />} onClick={() => setDialogo('password')}>
                Restablecer contraseña
              </Button>
            </div>
          </Card>

          <Card className="border-expense/30">
            <CardHeader title="Eliminar cuenta" description="Borra la cuenta y su perfil de forma permanente. Prefiera desactivarla para conservar el historial." />
            <div className="p-5">
              <Button variant="danger" icon={<Trash2 className="size-4" />} disabled={esPropia} onClick={() => setDialogo('eliminar')}>
                Eliminar
              </Button>
            </div>
          </Card>
        </div>
      </div>

      <ConfirmDialog
        open={dialogo === 'rol'}
        tone="primary"
        title="Cambiar rol"
        message={
          <>
            La cuenta pasará a tener el rol <strong className="text-fg">{etiquetaRol[rolSeleccionado]}</strong> y deberá iniciar sesión nuevamente.
            {esPropia && ' Si deja de ser administrador perderá el acceso a esta sección.'}
          </>
        }
        confirmLabel="Cambiar rol"
        loading={cambiarRol.isPending}
        onConfirm={confirmarRol}
        onClose={() => setDialogo(null)}
      />
      <ConfirmDialog
        open={dialogo === 'desactivar'}
        title="Desactivar cuenta"
        message="La cuenta no podrá iniciar sesión y sus sesiones abiertas se cerrarán. Se conservan su historial y su auditoría."
        confirmLabel="Desactivar"
        loading={cambiarEstado.isPending}
        onConfirm={() => aplicarEstado(false)}
        onClose={() => setDialogo(null)}
      />
      <ConfirmDialog
        open={dialogo === 'eliminar'}
        title="Eliminar cuenta"
        message={
          <>
            Se eliminará <strong className="text-fg">@{cuenta.userName}</strong> de forma permanente. Esta acción no se puede deshacer.
          </>
        }
        confirmLabel="Eliminar definitivamente"
        loading={eliminar.isPending}
        onConfirm={confirmarEliminacion}
        onClose={() => setDialogo(null)}
      />
      {dialogo === 'password' && <ResetPasswordDialog cuenta={cuenta} onClose={() => setDialogo(null)} />}
    </>
  )
}

function Dato({ label, value }: { label: string; value: ReactNode }) {
  return (
    <div>
      <dt className="text-xs text-fg-muted">{label}</dt>
      <dd className="mt-1 text-sm font-medium break-words">{value}</dd>
    </div>
  )
}
