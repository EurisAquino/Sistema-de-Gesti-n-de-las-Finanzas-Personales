import { useEffect, useMemo, useState } from 'react'
import { FileBarChart, Scale, TrendingDown, TrendingUp } from 'lucide-react'
import { toast } from 'sonner'
import { HistorialCortes, periodoAnterior, SimulacionCorteCard } from '@/features/cortes/components/ProcesoCorte'
import { mensajeDeError } from '@/shared/api/httpClient'
import { formatMesAnio, formatMesCorto, formatMoneda, rangos } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Card, CardHeader } from '@/shared/ui/Card'
import { BalanceChart } from '@/shared/ui/charts'
import { Alert, EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { Field, Input } from '@/shared/ui/Form'
import { StatCard } from '@/shared/ui/StatCard'
import {
  esCuentaSinVincular,
  useMiProximoCorte,
  useMisCortes,
  useMiSimulacionCorte,
  useProcesarMiCorte,
  useRevertirMiCorte,
  type FiltroMisCortes,
} from '../api/misFinanzas.api'
import { AvisoCuentaSinVincular } from '../components/AvisoCuentaSinVincular'

/**
 * Cortes mensuales del usuario financiero de la sesión: simular, procesar, revertir el último y consultar el reporte.
 * Cada corte es individual: no afecta los cortes ni los períodos de los demás usuarios.
 */
export function MisCortesPage() {
  const anioActual = new Date().getFullYear()
  const [filtro, setFiltro] = useState<FiltroMisCortes>({})
  const { data, isLoading, error } = useMisCortes(filtro)
  const revertir = useRevertirMiCorte()
  const actualizar = (cambios: Partial<FiltroMisCortes>) => setFiltro((actual) => ({ ...actual, ...cambios }))
  const evolucion = useMemo(
    () => [...(data?.cortes ?? [])].reverse().map((c) => ({ etiqueta: formatMesCorto(c.anio, c.mes), balance: c.balanceAlCorte })),
    [data],
  )

  if (esCuentaSinVincular(error)) {
    return (
      <>
        <PageHeader title="Mis cortes" />
        <AvisoCuentaSinVincular error={error} />
      </>
    )
  }

  return (
    <>
      <PageHeader title="Mis cortes" description="Cierre mensual de su período contable. Procesar su corte no afecta a otros usuarios." />

      <div className="mb-4">
        <ProcesarMiCorte />
      </div>

      <Card className="mb-4 flex flex-wrap items-end gap-3 p-4">
        <Field label="Fecha de corte desde" className="w-full sm:w-44">
          {(props) => <Input {...props} type="date" value={filtro.desde ?? ''} onChange={(e) => actualizar({ desde: e.target.value || undefined })} />}
        </Field>
        <Field label="Hasta" className="w-full sm:w-44">
          {(props) => <Input {...props} type="date" value={filtro.hasta ?? ''} onChange={(e) => actualizar({ hasta: e.target.value || undefined })} />}
        </Field>
        <div className="flex flex-wrap gap-1">
          <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.anio(anioActual))}>
            Este año
          </Button>
          <Button size="sm" variant="ghost" onClick={() => actualizar(rangos.anio(anioActual - 1))}>
            Año anterior
          </Button>
          <Button size="sm" variant="ghost" onClick={() => actualizar({ desde: undefined, hasta: undefined })}>
            Todo
          </Button>
        </div>
      </Card>

      {error && (
        <div className="mb-4">
          <Alert tone="danger">{mensajeDeError(error)}</Alert>
        </div>
      )}

      <div className="mb-4 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="Cortes" value={data?.cantidadCortes ?? 0} icon={<FileBarChart className="size-4" />} tone="info" loading={isLoading} />
        <StatCard label="Total ingresos" value={formatMoneda(data?.totalIngresos ?? 0)} icon={<TrendingUp className="size-4" />} tone="income" loading={isLoading} />
        <StatCard label="Total egresos" value={formatMoneda(data?.totalEgresos ?? 0)} icon={<TrendingDown className="size-4" />} tone="expense" loading={isLoading} />
        <StatCard label="Resultado neto" value={formatMoneda(data?.resultadoNeto ?? 0)} icon={<Scale className="size-4" />} tone="primary" loading={isLoading} />
      </div>

      {evolucion.length > 1 && (
        <Card className="mb-4">
          <CardHeader title="Evolución del balance al corte" />
          <div className="p-3">
            <BalanceChart datos={evolucion} />
          </div>
        </Card>
      )}

      <HistorialCortes
        cortes={data?.cortes}
        loading={isLoading}
        revirtiendo={revertir.isPending}
        vacio={<EmptyState title="Sin cortes en el rango" description="Procese su primer corte cuando finalice el período." />}
        onRevertir={(corte, alTerminar) =>
          revertir.mutate(corte.id, {
            onSuccess: () => {
              toast.success(`Corte de ${formatMesAnio(corte.anio, corte.mes)} revertido. El período volvió a quedar abierto.`)
              alTerminar()
            },
            onError: (e) => {
              toast.error(mensajeDeError(e))
              alTerminar()
            },
          })
        }
      />
    </>
  )
}

function ProcesarMiCorte() {
  const proximo = useMiProximoCorte()
  const [periodo, setPeriodo] = useState(periodoAnterior)
  const procesar = useProcesarMiCorte()

  // Propone el siguiente período pendiente.
  useEffect(() => {
    if (proximo.data) setPeriodo({ anio: proximo.data.anio, mes: proximo.data.mes })
  }, [proximo.data])

  const simulacion = useMiSimulacionCorte(periodo, periodo.anio >= 2000)

  return (
    <SimulacionCorteCard
      periodo={periodo}
      onPeriodoChange={setPeriodo}
      habilitado
      simulacion={simulacion}
      procesando={procesar.isPending}
      onProcesar={(alTerminar) =>
        procesar.mutate(periodo, {
          onSuccess: (procesado) => {
            toast.success(`Corte de ${formatMesAnio(procesado.anio, procesado.mes)} procesado. Balance: ${formatMoneda(procesado.balanceAlCorte)}.`)
            alTerminar()
          },
          onError: (e) => {
            toast.error(mensajeDeError(e))
            alTerminar()
          },
        })
      }
    />
  )
}
