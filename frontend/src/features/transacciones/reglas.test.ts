import { describe, expect, it } from 'vitest'
import type { EstadoLimiteEgresos } from './api'
import { describirLimite, montoContadoEnLimite, proyectarLimite, tarjetaEnmascarada, tarjetaValida } from './reglas'

const estadoBase: EstadoLimiteEgresos = {
  limite: 10_000,
  totalEgresos: 7_000,
  disponible: 3_000,
  porcentajeUtilizado: 70,
  nivel: 'Normal',
  periodoDesde: '2026-09-01',
  periodoHasta: '2026-09-30',
}

describe('proyectarLimite', () => {
  it('pasa a alerta al alcanzar el 80 %', () => {
    expect(proyectarLimite(estadoBase, 1_000).nivel).toBe('Alerta')
  })

  it('marca excedido cuando el nuevo gasto supera el límite', () => {
    const proyectado = proyectarLimite(estadoBase, 3_500)
    expect(proyectado.nivel).toBe('Excedido')
    expect(proyectado.disponible).toBe(-500)
  })

  it('ignora montos no válidos', () => {
    expect(proyectarLimite(estadoBase, Number.NaN).totalEgresos).toBe(7_000)
  })

  it('no evalúa cuando no hay límite', () => {
    expect(proyectarLimite({ ...estadoBase, limite: 0 }, 99_999).nivel).toBe('SinLimite')
  })
  it('al editar reemplaza el monto ya contado en lugar de sumarlo', () => {
    // 7.000 ya incluye el egreso original de 2.000: al corregirlo a 2.500 el total pasa a 7.500, no a 9.500.
    const proyectado = proyectarLimite(estadoBase, 2_500, 2_000)
    expect(proyectado.totalEgresos).toBe(7_500)
    expect(proyectado.nivel).toBe('Normal')
  })
})

describe('montoContadoEnLimite', () => {
  const egreso = { tipo: 'Egreso', estado: 'Activa', monto: 2_000, fechaTransaccion: '2026-09-10' } as const

  it('cuenta un egreso activo dentro del período', () => {
    expect(montoContadoEnLimite(egreso, estadoBase)).toBe(2_000)
  })

  it('no cuenta ingresos, anuladas, egresos de otro período ni registros nuevos', () => {
    expect(montoContadoEnLimite({ ...egreso, tipo: 'Ingreso' }, estadoBase)).toBe(0)
    expect(montoContadoEnLimite({ ...egreso, estado: 'Anulada' }, estadoBase)).toBe(0)
    expect(montoContadoEnLimite({ ...egreso, fechaTransaccion: '2026-08-31' }, estadoBase)).toBe(0)
    expect(montoContadoEnLimite(undefined, estadoBase)).toBe(0)
  })
})

describe('tarjetaEnmascarada', () => {
  it('reconoce el formato que guarda la API', () => {
    expect(tarjetaEnmascarada('**** **** **** 1111')).toBe(true)
    expect(tarjetaEnmascarada('4111 1111 1111 1111')).toBe(false)
    expect(tarjetaEnmascarada('**** 1111')).toBe(false)
  })
})

describe('describirLimite', () => {
  it('usa tono de peligro al exceder el límite', () => {
    expect(describirLimite({ nivel: 'Excedido', disponible: -100, porcentajeUtilizado: 101 }).tono).toBe('danger')
  })
})

describe('tarjetaValida', () => {
  it.each([
    ['4111 1111 1111 1111', true],
    ['5500-0000-0000-0004', true],
    ['4111111111111112', false],
    ['1234', false],
    ['4111 1111 1111 111a', false],
  ])('%s → %s', (numero, esperado) => {
    expect(tarjetaValida(numero)).toBe(esperado)
  })
})
