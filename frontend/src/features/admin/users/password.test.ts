import { describe, expect, it } from 'vitest'
import { cumplePoliticaPassword, generarPasswordTemporal } from './password'

describe('contraseñas temporales', () => {
  it('siempre cumplen la política de la API', () => {
    for (let i = 0; i < 200; i++) {
      expect(cumplePoliticaPassword(generarPasswordTemporal())).toBe(true)
    }
  })

  it('respetan la longitud solicitada y no se repiten', () => {
    const generadas = new Set(Array.from({ length: 50 }, () => generarPasswordTemporal(20)))

    expect([...generadas].every((p) => p.length === 20)).toBe(true)
    expect(generadas.size).toBe(50)
  })

  it.each(['Co1!a', 'sinmayusculas1!', 'SINMINUSCULAS1!', 'SinNumeros!!', 'SinSimbolos123'])('rechaza contraseñas débiles (%s)', (password) => {
    expect(cumplePoliticaPassword(password)).toBe(false)
  })

  it('acepta una contraseña que cumple todos los requisitos', () => {
    expect(cumplePoliticaPassword('Temporal123!')).toBe(true)
  })
})
