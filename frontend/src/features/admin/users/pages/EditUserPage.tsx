import { useQuery } from '@tanstack/react-query'
import { useNavigate, useParams } from 'react-router'
import { nombreCompleto } from '@/features/auth/session'
import { Card, CardHeader } from '@/shared/ui/Card'
import { PageHeader, Skeleton } from '@/shared/ui/Feedback'
import { cuentaQuery } from '../api/users.api'
import { CredentialsForm } from '../components/CredentialsForm'
import { CuentaNoDisponible, VolverA } from '../components/CuentaNavegacion'
import { PerfilCuentaForm } from '../components/UserForm'

export function EditUserPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const { data: cuenta, isLoading, error } = useQuery(cuentaQuery(id))

  if (isLoading) return <Skeleton className="h-96 w-full" />
  if (!cuenta) return <CuentaNoDisponible error={error} />

  return (
    <>
      <VolverA to={`/admin/users/${cuenta.id}`}>Detalle de la cuenta</VolverA>
      <PageHeader title="Editar cuenta" description={`${nombreCompleto(cuenta)} · @${cuenta.userName}`} />

      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader title="Datos del perfil" description="Nombre y datos de contacto." />
          <div className="p-5">
            <PerfilCuentaForm key={cuenta.updatedAt} cuenta={cuenta} onGuardado={() => navigate(`/admin/users/${cuenta.id}`)} />
          </div>
        </Card>
        <Card>
          <CardHeader title="Credenciales de acceso" description="Datos con los que la persona inicia sesión." />
          <div className="p-5">
            <CredentialsForm key={`${cuenta.email}|${cuenta.userName}`} cuenta={cuenta} />
          </div>
        </Card>
      </div>
    </>
  )
}
