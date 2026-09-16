import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Plus, UserPlus } from 'lucide-react'
import { Link } from 'react-router'
import { consultaTransaccionesQuery, limiteEgresosQuery, resumenTransaccionesQuery } from '@/features/transacciones/api'
import { TransaccionForm } from '@/features/transacciones/TransaccionForm'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { ResumenFinanciero } from './ResumenFinanciero'

export function DashboardPage() {
  const { usuario, cargando } = useUsuarioActivo()
  const [registrando, setRegistrando] = useState(false)

  if (!cargando && !usuario) {
    return (
      <Card className="mx-auto mt-10 max-w-lg">
        <EmptyState
          icon={<UserPlus className="size-6" />}
          title="Bienvenido a Finanzas Personales"
          description="Para comenzar, cree un usuario con su límite de egresos y fecha de corte."
          action={
            <Link to="/usuarios">
              <Button icon={<Plus className="size-4" />}>Crear usuario</Button>
            </Link>
          }
        />
      </Card>
    )
  }

  return (
    <>
      <PageHeader
        title={usuario ? `Hola, ${usuario.nombre.split(' ')[0]}` : 'Resumen'}
        description="Resumen de los últimos 6 meses."
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setRegistrando(true)} disabled={!usuario}>
            Registrar transacción
          </Button>
        }
      />
      {usuario && <ContenidoDashboard usuarioId={usuario.id} />}
      {registrando && <TransaccionForm onClose={() => setRegistrando(false)} />}
    </>
  )
}

function ContenidoDashboard({ usuarioId }: { usuarioId: number }) {
  const resumen = useQuery(resumenTransaccionesQuery(usuarioId))
  const limite = useQuery(limiteEgresosQuery(usuarioId))
  const ultimas = useQuery(consultaTransaccionesQuery({ usuarioId, tamanoPagina: 6, estado: 'Activa' }))

  return <ResumenFinanciero resumen={resumen} limite={limite} ultimas={ultimas} enlaceTransacciones="/transacciones" />
}
