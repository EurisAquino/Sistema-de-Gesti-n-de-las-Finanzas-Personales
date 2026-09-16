import ExcelJS from 'exceljs'
import { describe, expect, it } from 'vitest'
import { construirLibro, convertirValor, type ReporteExcel } from './excel'

interface Fila {
  id: number
  fecha: string
  concepto: string
  monto: number
}

const reporte: ReporteExcel<Fila> = {
  archivo: 'prueba',
  hoja: 'Transacciones',
  titulo: 'Consulta de transacciones',
  detalles: ['Usuario: Ana'],
  columnas: [
    { titulo: 'No.', valor: (f) => f.id, tipo: 'numero' },
    { titulo: 'Fecha', valor: (f) => f.fecha, tipo: 'fecha' },
    { titulo: 'Concepto', valor: (f) => f.concepto },
    { titulo: 'Monto', valor: (f) => f.monto, tipo: 'moneda', total: true },
  ],
  filas: [
    { id: 1, fecha: '2026-01-31', concepto: 'Compra, supermercado; "Nacional"', monto: 1_250.5 },
    { id: 2, fecha: '2026-02-01', concepto: 'Combustible', monto: 800 },
  ],
}

/** Genera el .xlsx y lo vuelve a abrir, como lo haría Excel. */
async function generarYLeer() {
  const buffer = await (await construirLibro(reporte)).xlsx.writeBuffer()
  const libro = new ExcelJS.Workbook()
  await libro.xlsx.load(buffer)
  return libro.getWorksheet('Transacciones')!
}

describe('construirLibro', () => {
  it('coloca cada dato en su propia columna, incluso con comas, punto y coma y comillas', async () => {
    const hoja = await generarYLeer()

    expect(hoja.getRow(4).values).toEqual([undefined, 'No.', 'Fecha', 'Concepto', 'Monto'])
    expect(hoja.getCell('A5').value).toBe(1)
    expect(hoja.getCell('C5').value).toBe('Compra, supermercado; "Nacional"')
    expect(hoja.getCell('D5').value).toBe(1_250.5)
    expect(hoja.getCell('C6').value).toBe('Combustible')
  })

  it('guarda fechas y montos como tipos nativos con formato', async () => {
    const hoja = await generarYLeer()
    const fecha = hoja.getCell('B5')

    expect(fecha.value).toBeInstanceOf(Date)
    expect((fecha.value as Date).toISOString().slice(0, 10)).toBe('2026-01-31')
    expect(fecha.numFmt).toBe('dd/mm/yyyy')
    expect(hoja.getCell('D5').numFmt).toContain('RD$')
  })

  it('incluye título, detalles y una fila de totales que respeta los filtros', async () => {
    const hoja = await generarYLeer()

    expect(hoja.getCell('A1').value).toBe('Consulta de transacciones')
    expect(String(hoja.getCell('A2').value)).toContain('Usuario: Ana')
    expect(hoja.getCell('A7').value).toBe('Total')
    expect(JSON.stringify(hoja.getCell('D7').value)).toContain('SUBTOTAL(109')
  })
})

describe('convertirValor', () => {
  it('convierte vacíos en celdas vacías', () => {
    expect(convertirValor('', 'texto')).toBeNull()
    expect(convertirValor(undefined, 'moneda')).toBeNull()
  })

  it('convierte fechas ISO sin desfase de zona horaria', () => {
    expect((convertirValor('2024-02-29', 'fecha') as Date).toISOString()).toBe('2024-02-29T00:00:00.000Z')
  })
})
