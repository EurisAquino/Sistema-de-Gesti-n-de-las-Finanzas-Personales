import type { ReactNode } from 'react'
import { Capacitor, SystemBars, SystemBarsStyle } from '@capacitor/core'
import { Keyboard } from '@capacitor/keyboard'
import { PrivacyScreen } from '@capacitor/privacy-screen'
import type { QueryClient } from '@tanstack/react-query'
import { ApiError, usarTransporte } from '@/shared/api/httpClient'
import { crearTransporteNativo } from '@/shared/api/transporteNativo'
import { CicloDeVidaNativo } from './CicloDeVidaNativo'

/**
 * Arranque de la app instalada. Solo lo importa main.tsx en la compilación `--mode mobile`: la web nunca lo carga.
 * Corre antes del primer render para que ninguna solicitud salga por el transporte web. Devuelve lo que la app debe
 * montar además de las rutas.
 */
export async function prepararMovil(queryClient: QueryClient): Promise<ReactNode> {
  // La compilación móvil abierta en un navegador (por ejemplo, para revisar estilos) sigue usando fetch.
  if (!Capacitor.isNativePlatform()) return null

  usarTransporte(crearTransporteNativo(import.meta.env.VITE_API_URL))
  refrescarTrasEscriturasSinRespuesta(queryClient)

  // Cada ajuste es independiente: si alguno falla, la app arranca igual.
  await Promise.allSettled([
    PrivacyScreen.enable(),
    // iOS oculta por defecto la barra sobre el teclado; el teclado decimal no tiene otra forma de cerrarse («OK»).
    Keyboard.setAccessoryBarVisible({ isVisible: true }),
    sincronizarBarraDeEstado(),
  ])

  return <CicloDeVidaNativo />
}

/**
 * Una escritura que salió sin recibir respuesta pudo guardarse. El mensaje pide revisar el historial antes de repetirla,
 * así que el historial se vuelve a consultar para mostrar el resultado real.
 */
function refrescarTrasEscriturasSinRespuesta(queryClient: QueryClient) {
  queryClient.getMutationCache().subscribe((evento) => {
    if (evento.type !== 'updated' || evento.action.type !== 'error') return
    const { error } = evento.action
    if (error instanceof ApiError && error.status === 0) {
      void queryClient.invalidateQueries({ predicate: (query) => query.queryKey[0] !== 'auth' })
    }
  })
}

/** El texto de la barra de estado sigue el tema de la app (clase `dark` en <html>, que gestiona useTheme). */
function sincronizarBarraDeEstado(): Promise<void> {
  let ultimo: SystemBarsStyle | undefined
  const aplicar = async () => {
    const estilo = document.documentElement.classList.contains('dark') ? SystemBarsStyle.Dark : SystemBarsStyle.Light
    if (estilo === ultimo) return
    ultimo = estilo
    await SystemBars.setStyle({ style: estilo })
  }
  new MutationObserver(() => void aplicar().catch(() => undefined)).observe(document.documentElement, { attributes: true, attributeFilter: ['class'] })
  return aplicar()
}
