import { useNavigate } from 'react-router'
import { Card } from '@/shared/ui/Card'
import { PageHeader } from '@/shared/ui/Feedback'
import { VolverA } from '../components/CuentaNavegacion'
import { CrearCuentaForm } from '../components/UserForm'

export function CreateUserPage() {
  const navigate = useNavigate()

  return (
    <>
      <VolverA to="/admin/users">Cuentas de acceso</VolverA>
      <PageHeader title="Nueva cuenta" description="La persona podrá iniciar sesión con el usuario o correo y la contraseña temporal." />
      <Card className="max-w-3xl p-6">
        <CrearCuentaForm onCreada={(cuenta) => navigate(`/admin/users/${cuenta.id}`, { replace: true })} onCancelar={() => navigate('/admin/users')} />
      </Card>
    </>
  )
}
