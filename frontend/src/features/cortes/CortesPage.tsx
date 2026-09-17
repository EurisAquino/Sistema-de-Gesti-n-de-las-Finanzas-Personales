import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Layers } from 'lucide-react'
import { toast } from 'sonner'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { mensajeDeError } from '@/shared/api/httpClient'
import { formatMesAnio, formatMoneda, NOMBRES_MESES } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Card, CardHeader } from '@/shared/ui/Card'
import { EmptyState, PageHeader } from '@/shared/ui/Feedback'
import { Field, Input, Select } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import {
  proximoCorteQuery,
  reporteCortesQuery,
  simulacionCorteQuery,
  useProcesarCorte,
  useProcesarLoteCortes,
  useRevertirCorte,
  type LoteCortes,
} from './api'
import { HistorialCortes, periodoAnterior, SimulacionCorteCard } from './components/ProcesoCorte'

export function CortesPage() {
  const { usuario, usuarios } = useUsuarioActivo()
  const [usuarioId, setUsuarioId] = useState<number>()
  const idSeleccionado = usuarioId ?? usuario?.id

  return (
    <>
      <PageHeader title="Proceso de corte mensual" description="Cierra el período contable de cada usuario: calcula balance inicial, ingresos, egresos y balance al corte." />

      <div className="grid gap-4 lg:grid-cols-5">
        <div className="lg:col-span-3">
          <ProcesarCorteCard usuarioId={idSeleccionado} onUsuarioChange={setUsuarioId} usuarios={usuarios} />
        </div>
        <div className="lg:col-span-2">
          <ProcesoLoteCard />
        </div>
      </div>

      {idSeleccionado && <HistorialUsuario usuarioId={idSeleccionado} />}
    </>
  )
}

function ProcesarCorteCard({ usuarioId, onUsuarioChange, usuarios }: { usuarioId?: number; onUsuarioChange: (id: number) => void; usuarios: { id: number; nombre: string }[] }) {
  const [periodo, setPeriodo] = useState(periodoAnterior)
  const procesar = useProcesarCorte()
  const proximo = useQuery({ ...proximoCorteQuery(usuarioId ?? 0), enabled: Boolean(usuarioId) })

  // Propone automáticamente el siguiente período pendiente del usuario.
  useEffect(() => {
    if (proximo.data) setPeriodo({ anio: proximo.data.anio, mes: proximo.data.mes })
  }, [proximo.data])

  const simulacion = useQuery({ ...simulacionCorteQuery({ usuarioId: usuarioId ?? 0, ...periodo }), enabled: Boolean(usuarioId) && periodo.anio >= 2000 })

  return (
    <SimulacionCorteCard
      selector={
        <Field label="Usuario">
          {(props) => (
            <Select {...props} value={usuarioId ?? ''} onChange={(e) => onUsuarioChange(Number(e.target.value))}>
              {usuarios.map((u) => (
                <option key={u.id} value={u.id}>
                  {u.nombre}
                </option>
              ))}
            </Select>
          )}
        </Field>
      }
      periodo={periodo}
      onPeriodoChange={setPeriodo}
      habilitado={Boolean(usuarioId)}
      sinSeleccion={<EmptyState title="Seleccione un usuario" description="Debe existir al menos un usuario activo." />}
      simulacion={simulacion}
      procesando={procesar.isPending}
      onProcesar={(alTerminar) =>
        usuarioId &&
        procesar.mutate(
          { usuarioId, ...periodo },
          {
            onSuccess: (procesado) => {
              toast.success(`Corte de ${formatMesAnio(procesado.anio, procesado.mes)} procesado. Balance: ${formatMoneda(procesado.balanceAlCorte)}.`)
              alTerminar()
            },
            onError: (error) => {
              toast.error(mensajeDeError(error))
              alTerminar()
            },
          },
        )
      }
    />
  )
}

function ProcesoLoteCard() {
  const [periodo, setPeriodo] = useState(periodoAnterior)
  const [resultado, setResultado] = useState<LoteCortes>()
  const lote = useProcesarLoteCortes()

  const ejecutar = () =>
    lote.mutate(periodo, {
      onSuccess: (respuesta) => {
        setResultado(respuesta)
        toast.success(`${respuesta.procesados.length} corte(s) procesado(s), ${respuesta.omitidos.length} omitido(s).`)
      },
      onError: (error) => toast.error(mensajeDeError(error)),
    })

  return (
    <Card className="h-full">
      <CardHeader title="Proceso por lote" description="Procesa el mismo período para todos los usuarios activos." />
      <div className="grid grid-cols-2 gap-3 p-6">
        <Field label="Año">
          {(props) => <Input {...props} type="number" min={2000} max={2100} value={periodo.anio} onChange={(e) => setPeriodo((p) => ({ ...p, anio: Number(e.target.value) }))} />}
        </Field>
        <Field label="Mes">
          {(props) => (
            <Select {...props} value={periodo.mes} onChange={(e) => setPeriodo((p) => ({ ...p, mes: Number(e.target.value) }))}>
              {NOMBRES_MESES.map((nombre, i) => (
                <option key={nombre} value={i + 1}>
                  {nombre}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <p className="col-span-2 text-xs text-fg-muted">Los usuarios que no cumplan las reglas (período no finalizado, fuera de secuencia o ya procesado) se omiten indicando el motivo.</p>
        <Button variant="secondary" className="col-span-2" icon={<Layers className="size-4" />} loading={lote.isPending} onClick={ejecutar}>
          Ejecutar proceso
        </Button>
      </div>

      {resultado && (
        <Modal open onClose={() => setResultado(undefined)} title={`Resultado · ${formatMesAnio(resultado.anio, resultado.mes)}`}>
          <h3 className="mb-2 text-sm font-semibold">Procesados ({resultado.procesados.length})</h3>
          {resultado.procesados.length === 0 && <p className="mb-4 text-sm text-fg-muted">Ninguno.</p>}
          <ul className="mb-4 divide-y divide-border text-sm">
            {resultado.procesados.map((c) => (
              <li key={c.id} className="flex justify-between py-2">
                <span>{c.usuario}</span>
                <span className="tabular font-medium">{formatMoneda(c.balanceAlCorte)}</span>
              </li>
            ))}
          </ul>
          <h3 className="mb-2 text-sm font-semibold">Omitidos ({resultado.omitidos.length})</h3>
          <ul className="divide-y divide-border text-sm">
            {resultado.omitidos.map((o) => (
              <li key={o.usuarioId} className="py-2">
                <p className="font-medium">{o.usuario}</p>
                <p className="text-fg-muted">{o.motivo}</p>
              </li>
            ))}
          </ul>
        </Modal>
      )}
    </Card>
  )
}

function HistorialUsuario({ usuarioId }: { usuarioId: number }) {
  const { data, isLoading } = useQuery(reporteCortesQuery({ usuarioId }))
  const revertir = useRevertirCorte()

  return (
    <HistorialCortes
      cortes={data?.cortes}
      loading={isLoading}
      revirtiendo={revertir.isPending}
      vacio={<EmptyState title="Sin cortes procesados" description="Procese el primer corte del usuario." />}
      onRevertir={(corte, alTerminar) =>
        revertir.mutate(corte.id, {
          onSuccess: () => {
            toast.success('Corte revertido.')
            alTerminar()
          },
          onError: (error) => toast.error(mensajeDeError(error)),
        })
      }
    />
  )
}
