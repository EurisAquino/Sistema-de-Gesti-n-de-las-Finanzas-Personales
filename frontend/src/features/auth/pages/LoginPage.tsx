import { Navigate, useLocation } from 'react-router'
import { Card } from '@/shared/ui/Card'
import { LoginForm } from '../components/LoginForm'
import { PantallaCargaSesion } from '../components/SessionStatus'
import { useAuth } from '../hooks/useAuth'
import { rutaDeRetorno } from '../session'

export function LoginPage() {
  const { estado, sesion } = useAuth()
  const location = useLocation()
  const from = (location.state as { from?: unknown } | null)?.from

  if (estado === 'cargando') return <PantallaCargaSesion />
  if (sesion) return <Navigate to={rutaDeRetorno(from)} replace />

  return (
    <main className="flex min-h-screen items-center justify-center px-4 py-10">
      <div className="w-full max-w-sm">
        <div className="mb-8 flex flex-col items-center text-center">
          <img src="/favicon.svg" alt="" className="mb-3 size-12" />
          <h1 className="text-2xl font-semibold tracking-tight">Finanzas Personales</h1>
          <p className="mt-1 text-sm text-fg-muted">Inicie sesión para continuar.</p>
        </div>
        <Card className="p-6">
          <LoginForm />
        </Card>
      </div>
    </main>
  )
}
