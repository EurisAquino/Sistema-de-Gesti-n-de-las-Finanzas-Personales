import { formatMoneda } from '@/shared/lib/format'
import type { EstadoLimiteEgresos, NivelLimite, Transaccion } from './api'

export const PORCENTAJE_ALERTA = 80

export interface DescripcionLimite {
  tono: 'success' | 'warning' | 'danger' | 'neutral'
  titulo: string
  mensaje: string
}

export function describirLimite(estado: Pick<EstadoLimiteEgresos, 'nivel' | 'disponible' | 'porcentajeUtilizado'>): DescripcionLimite {
  switch (estado.nivel) {
    case 'Excedido':
      return { tono: 'danger', titulo: 'Límite de egresos superado', mensaje: `Superó su límite del período en ${formatMoneda(-estado.disponible)}.` }
    case 'Alerta':
      return {
        tono: 'warning',
        titulo: 'Cerca del límite de egresos',
        mensaje: `Ha utilizado el ${Math.round(estado.porcentajeUtilizado)}% del límite. Disponible: ${formatMoneda(estado.disponible)}.`,
      }
    case 'Normal':
      return { tono: 'success', titulo: 'Dentro del límite', mensaje: `Disponible en el período: ${formatMoneda(estado.disponible)}.` }
    default:
      return { tono: 'neutral', titulo: 'Sin límite configurado', mensaje: 'Configure un límite en el usuario para recibir advertencias.' }
  }
}

/**
 * Anticipa cómo quedaría el límite si se guarda el egreso, antes de enviarlo al servidor.
 * Al editar, `montoYaContado` es lo que la versión actual del egreso ya suma en ese período (se reemplaza, no se acumula).
 */
export function proyectarLimite(estado: EstadoLimiteEgresos, montoNuevo: number, montoYaContado = 0) {
  if (estado.limite <= 0) return { ...estado, nivel: 'SinLimite' as NivelLimite }

  const totalEgresos = estado.totalEgresos - montoYaContado + (Number.isFinite(montoNuevo) && montoNuevo > 0 ? montoNuevo : 0)
  const porcentajeUtilizado = (totalEgresos / estado.limite) * 100
  const nivel: NivelLimite = totalEgresos > estado.limite ? 'Excedido' : porcentajeUtilizado >= PORCENTAJE_ALERTA ? 'Alerta' : 'Normal'

  return { ...estado, totalEgresos, porcentajeUtilizado, disponible: estado.limite - totalEgresos, nivel }
}

/** Monto que una transacción ya aporta al consumo del límite del período consultado: solo los egresos activos dentro de ese período. */
export function montoContadoEnLimite(
  transaccion: Pick<Transaccion, 'tipo' | 'estado' | 'monto' | 'fechaTransaccion'> | undefined,
  estado: Pick<EstadoLimiteEgresos, 'periodoDesde' | 'periodoHasta'>,
): number {
  if (!transaccion || transaccion.tipo !== 'Egreso' || transaccion.estado !== 'Activa') return 0
  return transaccion.fechaTransaccion >= estado.periodoDesde && transaccion.fechaTransaccion <= estado.periodoHasta ? transaccion.monto : 0
}

/** Formato con el que la API guarda la tarjeta (solo últimos 4 dígitos). */
export const tarjetaEnmascarada = (numero: string) => /^\*{4} \*{4} \*{4} \d{4}$/.test(numero.trim())

/** Validación de número de tarjeta (longitud 13-19 y dígito verificador de Luhn), igual que en la API. */
export function tarjetaValida(numero: string): boolean {
  if (!/^[\d\s-]+$/.test(numero)) return false
  const digitos = numero.replace(/\D/g, '')
  if (digitos.length < 13 || digitos.length > 19) return false

  let suma = 0
  let duplicar = false
  for (let i = digitos.length - 1; i >= 0; i--) {
    let digito = Number(digitos[i])
    if (duplicar) {
      digito *= 2
      if (digito > 9) digito -= 9
    }
    suma += digito
    duplicar = !duplicar
  }
  return suma % 10 === 0
}
