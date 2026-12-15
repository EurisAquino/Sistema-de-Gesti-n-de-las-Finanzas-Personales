import { StrictMode, type ReactNode } from 'react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router'
import { router } from '@/app/router'
import { AuthProvider } from '@/features/auth/components/AuthProvider'
import { UsuarioActivoProvider } from '@/features/usuarios/UsuarioActivoContext'
import { ApiError } from '@/shared/api/httpClient'
import './index.css'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 15_000,
      refetchOnWindowFocus: false,
      // Los errores 4xx son definitivos (validación, reglas de negocio); solo se reintentan fallos de red o de servidor.
      retry: (intentos, error) => !(error instanceof ApiError && error.status >= 400 && error.status < 500) && intentos < 2,
    },
  },
})

async function arrancar() {
  let extrasNativos: ReactNode = null
  // Solo la compilación móvil (vite build --mode mobile) incluye este bloque; en la web se elimina al compilar.
  if (import.meta.env.MODE === 'mobile') {
    try {
      const { prepararMovil } = await import('@/app/movil/prepararMovil')
      extrasNativos = await prepararMovil(queryClient)
    } catch (error) {
      // Mejor una app que informa errores de conexión que una pantalla en blanco.
      console.error('No se pudo preparar la app instalada.', error)
    }
  }

  createRoot(document.getElementById('root')!).render(
    <StrictMode>
      <QueryClientProvider client={queryClient}>
        <AuthProvider>
          <UsuarioActivoProvider>
            <RouterProvider router={router} />
            {extrasNativos}
          </UsuarioActivoProvider>
        </AuthProvider>
      </QueryClientProvider>
    </StrictMode>,
  )
}

void arrancar()
