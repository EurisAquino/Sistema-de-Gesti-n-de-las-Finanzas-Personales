import { describe, expect, it } from 'vitest'
import { esAdmin, nombreCompleto, rutaDeRetorno } from './session'
import type { Sesion } from './types/auth.types'

const sesion = (roles: Sesion['roles']): Sesion => ({ id: '1', userName: 'ana', email: 'ana@example.com', firstName: 'Ana', lastName: 'Pérez', roles })

describe('sesión', () => {
  it('identifica al administrador por sus roles', () => {
    expect(esAdmin(sesion(['Admin']))).toBe(true)
    expect(esAdmin(sesion(['User']))).toBe(false)
    expect(esAdmin(null)).toBe(false)
  })

  it('vuelve a la ruta interna solicitada antes del login', () => {
    expect(rutaDeRetorno('/admin/users?search=ana')).toBe('/admin/users?search=ana')
  })

  it.each(['/', '//evil.example', '/\\evil.example', 'https://evil.example', '/login', undefined, 42])(
    'entra a Mi resumen si no hay destino concreto o es inválido (%s)',
    (from) => {
      expect(rutaDeRetorno(from)).toBe('/mi-resumen')
    },
  )

  it('compone el nombre completo', () => {
    expect(nombreCompleto({ firstName: 'Ana', lastName: 'Pérez' })).toBe('Ana Pérez')
  })
})
