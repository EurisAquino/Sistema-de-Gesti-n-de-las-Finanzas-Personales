import { cn } from '@/shared/lib/cn'
import { formatFecha, formatFechaHora, formatMoneda } from '@/shared/lib/format'
import { Modal } from '@/shared/ui/Modal'
import type { Transaccion } from './api'

export function DetalleTransaccion({ transaccion: t, onClose }: { transaccion: Transaccion; onClose: () => void }) {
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
    ['Estado', t.estado],
    ['Comentario', t.comentario],
  ]

  return (
    <Modal open onClose={onClose} title={`Transacción No. ${t.id}`} size="sm">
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
              <dd className="text-right font-medium">{valor}</dd>
            </div>
          ))}
      </dl>
    </Modal>
  )
}
