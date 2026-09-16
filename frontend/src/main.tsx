import { StrictMode } from 'react'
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

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <UsuarioActivoProvider>
          <RouterProvider router={router} />
        </UsuarioActivoProvider>
      </AuthProvider>
    </QueryClientProvider>
  </StrictMode>,
)
