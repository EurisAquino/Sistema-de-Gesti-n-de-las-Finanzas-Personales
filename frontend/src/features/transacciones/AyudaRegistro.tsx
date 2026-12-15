import { Plus } from 'lucide-react'
import { Button } from '@/shared/ui/Button'

/**
 * Instrucción breve que acompaña al botón «Registrar transacción» (DEF-03). En pantallas sin barra lateral el botón es
 * el flotante «Registrar», y en las angostas los movimientos se corrigen desde su detalle, no con el lápiz de la fila.
 */
export function AyudaRegistro({ conEdicion = true }: { conEdicion?: boolean }) {
  return (
    <>
      ¿Primera vez? Pulse{' '}
      <strong className="font-semibold text-fg">
        <span className="lg:hidden">Registrar</span>
        <span className="max-lg:hidden">Registrar transacción</span>
      </strong>
      , elija si es Ingreso o Egreso y complete los campos marcados con <span className="text-expense">*</span>.
      {conEdicion && (
        <>
          <span className="max-md:hidden"> Para corregir un movimiento, use el lápiz de su fila.</span>
          <span className="md:hidden"> Para corregir un movimiento, tóquelo y pulse Editar.</span>
        </>
      )}
    </>
  )
}

/** En pantallas sin barra lateral (< lg) la acción Registrar flota sobre las pestañas y sigue a mano al desplazarse. */
export function BotonRegistrarFlotante({ onClick }: { onClick: () => void }) {
  return (
    <Button
      icon={<Plus className="size-5" />}
      onClick={onClick}
      aria-label="Registrar transacción"
      className="no-print fixed right-4 bottom-[calc(5rem+env(safe-area-inset-bottom))] z-20 shadow-overlay lg:hidden"
    >
      Registrar
    </Button>
  )
}
