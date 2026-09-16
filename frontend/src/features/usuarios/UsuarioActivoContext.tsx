import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { useUsuarios, type Usuario } from './api'

interface UsuarioActivoContextValue {
  usuario: Usuario | undefined
  usuarios: Usuario[]
  seleccionar: (id: number) => void
  cargando: boolean
}

const UsuarioActivoContext = createContext<UsuarioActivoContextValue | null>(null)
const CLAVE = 'finanzas.usuarioActivo'

function leerIdGuardado(): number | undefined {
  try {
    const valor = Number(localStorage.getItem(CLAVE))
    return Number.isInteger(valor) && valor > 0 ? valor : undefined
  } catch {
    return undefined
  }
}

/**
 * Usuario con el que se trabaja por defecto en el tablero, transacciones y cortes.
 * Los datos financieros son exclusivos de administradores, así que solo se consultan con esa sesión.
 */
export function UsuarioActivoProvider({ children }: { children: ReactNode }) {
  const { esAdmin } = useAuth()
  const { data, isLoading } = useUsuarios(esAdmin)
  const [idSeleccionado, setIdSeleccionado] = useState(leerIdGuardado)

  const usuarios = useMemo(() => (data ?? []).filter((u) => u.activo), [data])
  const usuario = usuarios.find((u) => u.id === idSeleccionado) ?? usuarios[0]

  const seleccionar = useCallback((id: number) => {
    setIdSeleccionado(id)
    try {
      localStorage.setItem(CLAVE, String(id))
    } catch {
      // Sin almacenamiento la selección solo dura la sesión.
    }
  }, [])

  const value = useMemo(() => ({ usuario, usuarios, seleccionar, cargando: isLoading }), [usuario, usuarios, seleccionar, isLoading])

  return <UsuarioActivoContext.Provider value={value}>{children}</UsuarioActivoContext.Provider>
}

export function useUsuarioActivo() {
  const context = useContext(UsuarioActivoContext)
  if (!context) throw new Error('useUsuarioActivo debe usarse dentro de UsuarioActivoProvider')
  return context
}
