import { describe, expect, it } from 'vitest'
import { formatDocumento, iniciales, parseFechaIso, toFechaIso } from './format'

describe('formatDocumento', () => {
  it('formatea una cédula de 11 dígitos', () => {
    expect(formatDocumento('00112345678')).toBe('001-1234567-8')
  })

  it('formatea un RNC de 9 dígitos', () => {
    expect(formatDocumento('101123456')).toBe('1-01-12345-6')
  })

  it('devuelve el valor original cuando la longitud no corresponde', () => {
    expect(formatDocumento('123')).toBe('123')
  })
})

describe('fechas ISO', () => {
  it('interpreta YYYY-MM-DD como fecha local sin desfase', () => {
    const fecha = parseFechaIso('2025-01-31')
    expect([fecha.getFullYear(), fecha.getMonth(), fecha.getDate()]).toEqual([2025, 0, 31])
  })

  it('convierte ida y vuelta sin perder el día', () => {
    expect(toFechaIso(parseFechaIso('2024-02-29'))).toBe('2024-02-29')
  })
})

describe('iniciales', () => {
  it('toma la primera letra de las dos primeras palabras', () => {
    expect(iniciales('ana maría pérez')).toBe('AM')
  })
})
