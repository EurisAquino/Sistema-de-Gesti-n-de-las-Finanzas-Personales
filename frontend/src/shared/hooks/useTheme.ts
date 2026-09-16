import { useCallback, useEffect, useState } from 'react'

type Tema = 'light' | 'dark'
const CLAVE = 'finanzas.tema'

function temaInicial(): Tema {
  try {
    const guardado = localStorage.getItem(CLAVE)
    if (guardado === 'light' || guardado === 'dark') return guardado
  } catch {
    // Almacenamiento no disponible: se usa la preferencia del sistema.
  }
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
}

export function useTheme() {
  const [tema, setTema] = useState<Tema>(temaInicial)

  useEffect(() => {
    document.documentElement.classList.toggle('dark', tema === 'dark')
    try {
      localStorage.setItem(CLAVE, tema)
    } catch {
      // Ignorar: la preferencia solo no se recordará.
    }
  }, [tema])

  const alternar = useCallback(() => setTema((actual) => (actual === 'dark' ? 'light' : 'dark')), [])

  return { tema, alternar }
}
