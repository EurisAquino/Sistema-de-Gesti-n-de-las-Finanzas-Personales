const LOCALE = 'es-DO'

const moneda = new Intl.NumberFormat(LOCALE, { style: 'currency', currency: 'DOP', minimumFractionDigits: 2 })
const monedaCompacta = new Intl.NumberFormat(LOCALE, { style: 'currency', currency: 'DOP', notation: 'compact', maximumFractionDigits: 1 })
const numero = new Intl.NumberFormat(LOCALE, { maximumFractionDigits: 2 })
const fechaCorta = new Intl.DateTimeFormat(LOCALE, { day: '2-digit', month: 'short', year: 'numeric' })
const fechaHora = new Intl.DateTimeFormat(LOCALE, { dateStyle: 'medium', timeStyle: 'short' })
const mesLargo = new Intl.DateTimeFormat(LOCALE, { month: 'long', year: 'numeric' })
const mesCorto = new Intl.DateTimeFormat(LOCALE, { month: 'short' })

export const formatMoneda = (valor: number) => moneda.format(valor)
export const formatMonedaCompacta = (valor: number) => monedaCompacta.format(valor)
export const formatNumero = (valor: number) => numero.format(valor)

/** Convierte una fecha ISO sin hora (YYYY-MM-DD) en fecha local, evitando desfases por zona horaria. */
export function parseFechaIso(iso: string): Date {
  const [anio, mes, dia] = iso.split('-').map(Number)
  return new Date(anio, mes - 1, dia)
}

export function toFechaIso(fecha: Date): string {
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')
  return `${fecha.getFullYear()}-${mes}-${dia}`
}

export const hoyIso = () => toFechaIso(new Date())

export const formatFecha = (iso: string) => fechaCorta.format(parseFechaIso(iso))
export const formatFechaHora = (iso: string) => fechaHora.format(new Date(iso))

const capitalizar = (texto: string) => texto.charAt(0).toUpperCase() + texto.slice(1)

export const formatMesAnio = (anio: number, mes: number) => capitalizar(mesLargo.format(new Date(anio, mes - 1, 1)))
export const formatMesCorto = (anio: number, mes: number) =>
  `${capitalizar(mesCorto.format(new Date(anio, mes - 1, 1))).replace('.', '')} ${String(anio).slice(2)}`

export const NOMBRES_MESES = Array.from({ length: 12 }, (_, i) =>
  capitalizar(new Intl.DateTimeFormat(LOCALE, { month: 'long' }).format(new Date(2000, i, 1))),
)

/** Cédula: 001-1234567-8 · RNC: 1-01-12345-6 */
export function formatDocumento(documento: string): string {
  const d = documento.replace(/\D/g, '')
  if (d.length === 11) return `${d.slice(0, 3)}-${d.slice(3, 10)}-${d.slice(10)}`
  if (d.length === 9) return `${d.slice(0, 1)}-${d.slice(1, 3)}-${d.slice(3, 8)}-${d.slice(8)}`
  return documento
}

export function iniciales(nombre: string): string {
  return nombre
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((parte) => parte[0]!.toUpperCase())
    .join('')
}

export interface RangoFechas {
  desde: string
  hasta: string
}

export const rangos = {
  esteMes(): RangoFechas {
    const hoy = new Date()
    return { desde: toFechaIso(new Date(hoy.getFullYear(), hoy.getMonth(), 1)), hasta: toFechaIso(hoy) }
  },
  mesAnterior(): RangoFechas {
    const hoy = new Date()
    return {
      desde: toFechaIso(new Date(hoy.getFullYear(), hoy.getMonth() - 1, 1)),
      hasta: toFechaIso(new Date(hoy.getFullYear(), hoy.getMonth(), 0)),
    }
  },
  ultimosDias(dias: number): RangoFechas {
    const hoy = new Date()
    return { desde: toFechaIso(new Date(hoy.getFullYear(), hoy.getMonth(), hoy.getDate() - dias + 1)), hasta: toFechaIso(hoy) }
  },
  anio(anio: number): RangoFechas {
    return { desde: `${anio}-01-01`, hasta: `${anio}-12-31` }
  },
}
