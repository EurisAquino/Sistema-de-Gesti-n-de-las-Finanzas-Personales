/** Instrucción breve que acompaña al botón «Registrar transacción» (DEF-03). */
export function AyudaRegistro({ conEdicion = true }: { conEdicion?: boolean }) {
  return (
    <>
      ¿Primera vez? Pulse <strong className="font-semibold text-fg">Registrar transacción</strong>, elija si es Ingreso o Egreso y complete los campos marcados con{' '}
      <span className="text-expense">*</span>.{conEdicion && ' Para corregir un movimiento, use el lápiz de su fila.'}
    </>
  )
}
