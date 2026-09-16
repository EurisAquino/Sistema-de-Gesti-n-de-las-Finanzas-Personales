import type { Workbook } from 'exceljs'
import { formatFechaHora } from './format'

export type TipoColumna = 'texto' | 'numero' | 'moneda' | 'fecha' | 'fechaHora'

export interface ColumnaExcel<T> {
  titulo: string
  valor: (fila: T) => string | number | null | undefined
  tipo?: TipoColumna
  /** Ancho en caracteres; si se omite se calcula según el contenido. */
  ancho?: number
  /** Agrega un subtotal (respeta los filtros aplicados en Excel) en la fila de totales. */
  total?: boolean
}

export interface ReporteExcel<T> {
  /** Nombre del archivo sin extensión. */
  archivo: string
  /** Nombre de la hoja (máximo 31 caracteres). */
  hoja: string
  titulo: string
  /** Líneas descriptivas bajo el título, por ejemplo los filtros aplicados. */
  detalles?: string[]
  columnas: ColumnaExcel<T>[]
  filas: T[]
}

type ValorCelda = string | number | Date | null

const FORMATOS: Record<TipoColumna, string | undefined> = {
  texto: undefined,
  numero: '#,##0',
  moneda: '"RD$"#,##0.00;[Red]-"RD$"#,##0.00',
  fecha: 'dd/mm/yyyy',
  fechaHora: 'dd/mm/yyyy hh:mm',
}

const COLOR_MARCA = 'FF0F8F78'
const COLOR_TEXTO_SECUNDARIO = 'FF64748B'
const COLOR_BORDE = 'FFCBD5E1'
const FILA_ENCABEZADO = 4
const MIME_XLSX = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'

/**
 * Convierte el valor al tipo nativo de Excel. Excel no maneja zonas horarias: las fechas se construyen
 * en UTC con los componentes locales para que se vean exactamente como en la aplicación.
 */
export function convertirValor(valor: string | number | null | undefined, tipo: TipoColumna): ValorCelda {
  if (valor === null || valor === undefined || valor === '') return null

  switch (tipo) {
    case 'numero':
    case 'moneda':
      return typeof valor === 'number' ? valor : Number(valor)
    case 'fecha': {
      const [anio, mes, dia] = String(valor).slice(0, 10).split('-').map(Number)
      return new Date(Date.UTC(anio, mes - 1, dia))
    }
    case 'fechaHora': {
      const fecha = new Date(valor)
      return new Date(fecha.getTime() - fecha.getTimezoneOffset() * 60_000)
    }
    default:
      return String(valor)
  }
}

function anchoSugerido<T>(columna: ColumnaExcel<T>, filas: T[]): number {
  if (columna.ancho) return columna.ancho
  const minimos: Record<TipoColumna, number> = { texto: 12, numero: 10, moneda: 16, fecha: 12, fechaHora: 18 }
  const largoMaximo = filas.reduce((maximo, fila) => Math.max(maximo, String(columna.valor(fila) ?? '').length), columna.titulo.length)
  return Math.min(Math.max(largoMaximo + 2, minimos[columna.tipo ?? 'texto']), 50)
}

export async function construirLibro<T>(reporte: ReporteExcel<T>): Promise<Workbook> {
  // ExcelJS pesa bastante: se carga solo cuando el usuario exporta.
  const { default: ExcelJS } = await import('exceljs')
  const { columnas, filas } = reporte
  const tieneTotales = columnas.some((c) => c.total)
  const ultimaColumna = columnas.length

  const libro = new ExcelJS.Workbook()
  libro.creator = 'Finanzas Personales'
  libro.created = new Date()

  const hoja = libro.addWorksheet(reporte.hoja.slice(0, 31), {
    views: [{ state: 'frozen', ySplit: FILA_ENCABEZADO, showGridLines: false }],
    pageSetup: { orientation: 'landscape', fitToPage: true, fitToWidth: 1, fitToHeight: 0, printTitlesRow: `${FILA_ENCABEZADO}:${FILA_ENCABEZADO}` },
  })

  hoja.mergeCells(1, 1, 1, ultimaColumna)
  const titulo = hoja.getCell(1, 1)
  titulo.value = reporte.titulo
  titulo.font = { size: 16, bold: true, color: { argb: COLOR_MARCA } }
  hoja.getRow(1).height = 26

  hoja.mergeCells(2, 1, 2, ultimaColumna)
  const detalle = hoja.getCell(2, 1)
  detalle.value = [`Generado el ${formatFechaHora(new Date().toISOString())}`, ...(reporte.detalles ?? [])].join('   ·   ')
  detalle.font = { size: 10, color: { argb: COLOR_TEXTO_SECUNDARIO } }

  hoja.addTable({
    name: 'Datos',
    ref: `A${FILA_ENCABEZADO}`,
    headerRow: true,
    totalsRow: tieneTotales,
    style: { theme: 'TableStyleLight1', showRowStripes: true },
    columns: columnas.map((columna, indice) => ({
      name: columna.titulo,
      filterButton: true,
      totalsRowLabel: indice === 0 && tieneTotales ? 'Total' : undefined,
      totalsRowFunction: columna.total ? 'sum' : 'none',
    })),
    // Una tabla de Excel necesita al menos una fila de datos.
    rows: (filas.length > 0 ? filas : [undefined]).map((fila) =>
      columnas.map((columna) => (fila === undefined ? null : convertirValor(columna.valor(fila), columna.tipo ?? 'texto'))),
    ),
  })

  const encabezado = hoja.getRow(FILA_ENCABEZADO)
  encabezado.height = 22
  const primeraFilaDatos = FILA_ENCABEZADO + 1
  const filaTotales = primeraFilaDatos + Math.max(filas.length, 1)

  columnas.forEach((columna, indice) => {
    const tipo = columna.tipo ?? 'texto'
    const numeroColumna = indice + 1
    const alineacion = tipo === 'texto' ? 'left' : 'right'
    hoja.getColumn(numeroColumna).width = anchoSugerido(columna, filas)

    const celdaEncabezado = encabezado.getCell(numeroColumna)
    celdaEncabezado.font = { bold: true, color: { argb: 'FFFFFFFF' } }
    celdaEncabezado.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: COLOR_MARCA } }
    celdaEncabezado.alignment = { vertical: 'middle', horizontal: alineacion }

    for (let fila = primeraFilaDatos; fila <= filaTotales; fila++) {
      const celda = hoja.getCell(fila, numeroColumna)
      const esTotal = tieneTotales && fila === filaTotales
      if (FORMATOS[tipo]) celda.numFmt = FORMATOS[tipo]
      celda.alignment = { vertical: 'middle', horizontal: alineacion, wrapText: tipo === 'texto' && !esTotal }
      if (esTotal) {
        celda.font = { bold: true }
        celda.border = { top: { style: 'medium', color: { argb: COLOR_MARCA } } }
      } else {
        celda.border = { bottom: { style: 'hair', color: { argb: COLOR_BORDE } } }
      }
    }
  })

  return libro
}

export async function exportarExcel<T>(reporte: ReporteExcel<T>): Promise<void> {
  const libro = await construirLibro(reporte)
  const contenido = await libro.xlsx.writeBuffer()
  descargarArchivo(`${reporte.archivo}.xlsx`, new Blob([contenido], { type: MIME_XLSX }))
}

function descargarArchivo(nombre: string, archivo: Blob) {
  const url = URL.createObjectURL(archivo)
  const enlace = document.createElement('a')
  enlace.href = url
  enlace.download = nombre
  enlace.click()
  URL.revokeObjectURL(url)
}
