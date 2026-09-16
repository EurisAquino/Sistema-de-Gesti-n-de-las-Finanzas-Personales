import type { CatalogoConfig } from './CatalogoSimplePage'

export const catalogosConfig = {
  tiposEgreso: {
    ruta: 'tipos-egreso',
    titulo: 'Tipos de egreso',
    singular: 'tipo de egreso',
    descripcion: 'Naturaleza del egreso: gasto, inversión, costo, etc.',
    ejemplo: 'Inversión',
  },
  tiposIngreso: {
    ruta: 'tipos-ingreso',
    titulo: 'Tipos de ingreso',
    singular: 'tipo de ingreso',
    descripcion: 'Origen del ingreso: salario base, horas extras, comisiones, etc.',
    ejemplo: 'Comisiones',
  },
  renglones: {
    ruta: 'renglones-egreso',
    titulo: 'Renglones de egreso',
    singular: 'renglón',
    descripcion: 'Clasificación de los egresos: comida, combustible, recreación, etc.',
    ejemplo: 'Recreación',
  },
  tiposPago: {
    ruta: 'tipos-pago',
    titulo: 'Tipos de pago',
    singular: 'tipo de pago',
    descripcion: 'Medios de pago disponibles: efectivo, tarjeta, cheque, etc.',
    ejemplo: 'Cheque',
  },
} satisfies Record<string, CatalogoConfig>
