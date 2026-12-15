import { Ban, Pencil } from 'lucide-react'
import { cn } from '@/shared/lib/cn'
import { formatFecha, formatFechaHora, formatMoneda } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Modal } from '@/shared/ui/Modal'
import type { Transaccion } from './api'

interface DetalleTransaccionProps {
  transaccion: Transaccion
  onClose: () => void
  /** Si se indica, una transacción activa muestra el botón para editarla. */
  onEditar?: (transaccion: Transaccion) => void
  /** Si se indica, una transacción activa muestra el botón para anularla (la lista móvil no tiene acciones por fila). */
  onAnular?: (transaccion: Transaccion) => void
}

export function DetalleTransaccion({ transaccion: t, onClose, onEditar, onAnular }: DetalleTransaccionProps) {
  const filas: [string, string | null][] = [
    ['Tipo', t.tipo],
    ['Usuario', t.usuario],
    ['Concepto', t.concepto],
    [t.tipo === 'Ingreso' ? 'Tipo de ingreso' : 'Tipo de egreso', t.tipoConcepto],
    ['Renglón', t.renglonEgreso],
    ['Tipo de pago', t.tipoPago],
    ['No. tarjeta', t.numeroTarjeta],
    ['Fecha de transacción', formatFecha(t.fechaTransaccion)],
    ['Fecha de registro', formatFechaHora(t.fechaRegistro)],
    ['Última modificación', t.fechaModificacion && formatFechaHora(t.fechaModificacion)],
    ['Estado', t.estado],
    ['Comentario', t.comentario],
  ]
  const editable = Boolean(onEditar) && t.estado === 'Activa'
  const anulable = Boolean(onAnular) && t.estado === 'Activa'

  return (
    <Modal
      open
      pantallaCompletaEnMovil
      onClose={onClose}
      title={`Transacción No. ${t.id}`}
      size="sm"
      footer={
        (editable || anulable) && (
          <>
            {anulable && (
              <Button variant="outline" icon={<Ban className="size-4 text-expense" />} onClick={() => onAnular?.(t)} className="mr-auto">
                <span className="text-expense">Anular</span>
              </Button>
            )}
            <Button variant="secondary" onClick={onClose}>
              Cerrar
            </Button>
            {editable && (
              <Button icon={<Pencil className="size-4" />} onClick={() => onEditar?.(t)}>
                Editar
              </Button>
            )}
          </>
        )
      }
    >
      <p className={cn('tabular mb-4 text-3xl font-semibold', t.tipo === 'Ingreso' ? 'text-income' : 'text-fg')}>
        {t.tipo === 'Ingreso' ? '+' : '−'}
        {formatMoneda(t.monto)}
      </p>
      <dl className="divide-y divide-border text-sm">
        {filas
          .filter(([, valor]) => valor)
          .map(([etiqueta, valor]) => (
            <div key={etiqueta} className="flex justify-between gap-4 py-2">
              <dt className="text-fg-muted">{etiqueta}</dt>
              <dd className="text-right font-medium [overflow-wrap:anywhere]">{valor}</dd>
            </div>
          ))}
      </dl>
    </Modal>
  )
}
