import { useState } from 'react'
import { Plus } from 'lucide-react'
import { ResumenFinanciero } from '@/features/dashboard/ResumenFinanciero'
import { AyudaRegistro } from '@/features/transacciones/AyudaRegistro'
import { TransaccionForm } from '@/features/transacciones/TransaccionForm'
import { mensajeDeError } from '@/shared/api/httpClient'
import { Button } from '@/shared/ui/Button'
import { Alert, PageHeader, Skeleton } from '@/shared/ui/Feedback'
import { esCuentaSinVincular, useMiLimiteEgresos, useMiResumen, useMisTransacciones, useMiUsuarioFinanciero } from '../api/misFinanzas.api'
import { AvisoCuentaSinVincular } from '../components/AvisoCuentaSinVincular'

/** Tablero del usuario con sus propios indicadores: mismos componentes que el resumen del administrador. */
export function MiResumenPage() {
  const { data: usuario, isLoading, error } = useMiUsuarioFinanciero()
  const [registrando, setRegistrando] = useState(false)

  if (isLoading) return <Skeleton className="h-96 w-full" />

  if (esCuentaSinVincular(error)) {
    return (
      <>
        <PageHeader title="Mi resumen" />
        <AvisoCuentaSinVincular error={error} />
      </>
    )
  }

  if (!usuario) return <Alert tone="danger">{mensajeDeError(error)}</Alert>

  return (
    <>
      <PageHeader
        title={`Hola, ${usuario.nombre.split(' ')[0]}`}
        description="Resumen de sus últimos 6 meses."
        actionsHint={usuario.activo ? <AyudaRegistro conEdicion={false} /> : undefined}
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setRegistrando(true)} disabled={!usuario.activo}>
            Registrar transacción
          </Button>
        }
      />
      <ContenidoMiResumen />
      {registrando && <TransaccionForm usuarioPropio={usuario} onClose={() => setRegistrando(false)} />}
    </>
  )
}

function ContenidoMiResumen() {
  const resumen = useMiResumen()
  const limite = useMiLimiteEgresos()
  const ultimas = useMisTransacciones({ tamanoPagina: 6, estado: 'Activa' })

  return <ResumenFinanciero resumen={resumen} limite={limite} ultimas={ultimas} enlaceTransacciones="/mis-finanzas" />
}
