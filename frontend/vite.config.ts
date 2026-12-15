/// <reference types="vitest/config" />
import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv, type Plugin } from 'vite'

/** Modo de la compilación que empaqueta Capacitor para iOS y Android: `vite build --mode mobile` (ver docs/movil.md). */
const MODO_MOVIL = 'mobile'

export default defineConfig(({ mode }) => ({
  plugins: [react(), tailwindcss(), ...(mode === MODO_MOVIL ? [compilacionMovil(loadEnv(mode, process.cwd(), 'VITE_'))] : [])],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5173,
    proxy: {
      '/api': { target: 'http://localhost:5080', changeOrigin: true },
    },
  },
  test: {
    environment: 'node',
    include: ['src/**/*.test.ts'],
  },
}))

/**
 * Ajustes que solo necesita la app instalada; la web no pasa por aquí.
 * - La app no tiene el proxy de Vite: VITE_API_URL debe ser la URL absoluta y HTTPS de la API, terminada en /api.
 * - La interfaz se extiende bajo la barra de estado (viewport-fit=cover); los márgenes salen de env(safe-area-inset-*).
 * - Sin Google Fonts: arrancar no depende de un servicio externo y iOS usa la fuente del sistema, la primera de --font-sans.
 */
function compilacionMovil(env: Record<string, string>): Plugin {
  return {
    name: 'finora-compilacion-movil',
    configResolved() {
      validarUrlApi(env.VITE_API_URL)
    },
    transformIndexHtml(html) {
      const resultado = html
        .replace('content="width=device-width, initial-scale=1.0"', 'content="width=device-width, initial-scale=1.0, viewport-fit=cover"')
        .replace(/\n\s*<link [^>]*https:\/\/fonts\.(?:googleapis|gstatic)\.com[^>]*>/g, '')
      if (!resultado.includes('viewport-fit=cover') || resultado.includes('fonts.googleapis.com')) {
        throw new Error('index.html cambió: revise los ajustes de la compilación móvil en vite.config.ts.')
      }
      return resultado
    },
  }
}

function validarUrlApi(valor: string | undefined) {
  const ayuda = 'Defina VITE_API_URL en frontend/.env.mobile.local (o en el entorno), por ejemplo https://api.su-dominio.com/api.'
  if (!valor) throw new Error(`La compilación móvil necesita la URL de la API. ${ayuda}`)

  let url: URL
  try {
    url = new URL(valor)
  } catch {
    throw new Error(`VITE_API_URL no es una URL válida. ${ayuda}`)
  }
  // Los mensajes nunca repiten usuario, contraseña ni parámetros: los registros de compilación pueden compartirse.
  const mostrada = `${url.protocol}//${url.host}${url.pathname}`

  const problemas = [
    url.protocol !== 'https:' && 'debe usar HTTPS (iOS bloquea HTTP y no se añaden excepciones de App Transport Security)',
    (url.username || url.password) && 'no debe incluir usuario ni contraseña',
    (url.search || url.hash) && 'no debe incluir parámetros ni fragmentos',
    url.pathname !== '/api' && 'debe terminar exactamente en /api (el cliente añade /auth/… y /me/…)',
    ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname) && 'no puede ser localhost: en el teléfono, localhost es el propio teléfono',
    /(^|\.)example\.(com|org|net)$/.test(url.hostname) && 'sigue siendo el dominio de ejemplo de la documentación',
  ].filter(Boolean)
  if (problemas.length > 0) throw new Error(`VITE_API_URL («${mostrada}») ${problemas.join('; ')}. ${ayuda}`)

  if (url.hostname.endsWith('.invalid')) {
    console.warn(`\n[finora] VITE_API_URL usa el dominio reservado ${url.hostname}: la app compila, pero no podrá conectarse a la API.\n`)
  }
}
