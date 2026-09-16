import { Suspense, useState } from 'react'
import {
  ArrowLeftRight,
  CalendarCheck,
  CircleUser,
  Coins,
  CreditCard,
  FileBarChart,
  Layers,
  LayoutDashboard,
  LogOut,
  Menu,
  Moon,
  PiggyBank,
  Receipt,
  Sun,
  Tags,
  UserCog,
  Users,
  Wallet,
  X,
  type LucideIcon,
} from 'lucide-react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { toast, Toaster } from 'sonner'
import { etiquetaRol } from '@/features/admin/users/api/users.api'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { nombreCompleto } from '@/features/auth/session'
import { useMisUsuariosFinancieros } from '@/features/mis-finanzas/api/misFinanzas.api'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { mensajeDeError } from '@/shared/api/httpClient'
import { useTheme } from '@/shared/hooks/useTheme'
import { cn } from '@/shared/lib/cn'
import { iniciales } from '@/shared/lib/format'
import { IconButton } from '@/shared/ui/Button'
import { Skeleton } from '@/shared/ui/Feedback'

interface ItemNavegacion {
  to: string
  label: string
  icon: LucideIcon
}

interface SeccionNavegacion {
  titulo: string
  items: ItemNavegacion[]
  /** Solo se muestra a administradores; la API igualmente responde 403 a cualquier otro rol. */
  soloAdmin?: boolean
}

const secciones: SeccionNavegacion[] = [
  { titulo: 'General', soloAdmin: true, items: [{ to: '/', label: 'Resumen', icon: LayoutDashboard }] },
  {
    titulo: 'Operaciones',
    soloAdmin: true,
    items: [
      { to: '/transacciones', label: 'Transacciones', icon: ArrowLeftRight },
      { to: '/cortes', label: 'Corte mensual', icon: CalendarCheck },
      { to: '/reportes/cortes', label: 'Reporte de cortes', icon: FileBarChart },
    ],
  },
  {
    titulo: 'Catálogos',
    items: [
      { to: '/catalogos/egresos', label: 'Egresos', icon: Receipt },
      { to: '/catalogos/ingresos', label: 'Ingresos', icon: Wallet },
      { to: '/catalogos/tipos-egreso', label: 'Tipos de egreso', icon: Tags },
      { to: '/catalogos/tipos-ingreso', label: 'Tipos de ingreso', icon: Coins },
      { to: '/catalogos/renglones', label: 'Renglones', icon: Layers },
      { to: '/catalogos/tipos-pago', label: 'Tipos de pago', icon: CreditCard },
    ],
  },
  {
    titulo: 'Administración',
    soloAdmin: true,
    items: [
      { to: '/usuarios', label: 'Usuarios', icon: Users },
      { to: '/admin/users', label: 'Cuentas de acceso', icon: UserCog },
    ],
  },
  {
    titulo: 'Mi cuenta',
    items: [
      { to: '/mi-resumen', label: 'Mi resumen', icon: LayoutDashboard },
      { to: '/mis-finanzas', label: 'Mis transacciones', icon: PiggyBank },
      { to: '/mis-cortes', label: 'Mis cortes', icon: CalendarCheck },
      { to: '/profile', label: 'Mi perfil', icon: CircleUser },
    ],
  },
]

export function AppLayout() {
  const [menuAbierto, setMenuAbierto] = useState(false)
  const { tema, alternar } = useTheme()
  const { esAdmin } = useAuth()

  return (
    <div className="min-h-screen lg:grid lg:grid-cols-[16rem_1fr]">
      <aside
        className={cn(
          'no-print fixed inset-y-0 left-0 z-40 flex w-64 flex-col border-r border-border bg-surface transition-transform lg:sticky lg:top-0 lg:h-screen lg:translate-x-0',
          menuAbierto ? 'translate-x-0 shadow-2xl' : '-translate-x-full',
        )}
      >
        <div className="flex h-16 items-center justify-between px-5">
          <div className="flex items-center gap-2.5">
            <img src="/favicon.svg" alt="" className="size-8" />
            <div className="leading-tight">
              <p className="text-sm font-semibold">Finanzas</p>
              <p className="text-xs text-fg-muted">Personales</p>
            </div>
          </div>
          <IconButton label="Cerrar menú" className="lg:hidden" onClick={() => setMenuAbierto(false)}>
            <X className="size-5" />
          </IconButton>
        </div>

        <nav className="flex-1 overflow-y-auto px-3 pb-6" aria-label="Principal">
          {secciones
            .filter((seccion) => !seccion.soloAdmin || esAdmin)
            .map((seccion) => (
              <div key={seccion.titulo} className="mt-4">
                <p className="px-3 pb-1.5 text-[11px] font-semibold tracking-wider text-fg-subtle uppercase">{seccion.titulo}</p>
                <ul className="space-y-0.5">
                  {seccion.items.map(({ to, label, icon: Icono }) => (
                    <li key={to}>
                      <NavLink
                        to={to}
                        end={to === '/' || to === '/admin/users'}
                        onClick={() => setMenuAbierto(false)}
                        className={({ isActive }) =>
                          cn(
                            'flex items-center gap-3 rounded-xl px-3 py-2 text-sm font-medium transition-colors',
                            isActive ? 'bg-primary-soft text-primary' : 'text-fg-muted hover:bg-surface-muted hover:text-fg',
                          )
                        }
                      >
                        <Icono className="size-4.5" aria-hidden />
                        {label}
                      </NavLink>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
        </nav>
      </aside>

      {menuAbierto && <div className="fixed inset-0 z-30 bg-slate-950/40 lg:hidden" onClick={() => setMenuAbierto(false)} aria-hidden />}

      <div className="flex min-w-0 flex-col">
        <header className="no-print sticky top-0 z-20 flex h-16 items-center gap-3 border-b border-border bg-bg/80 px-4 backdrop-blur-md sm:px-6">
          <IconButton label="Abrir menú" className="lg:hidden" onClick={() => setMenuAbierto(true)}>
            <Menu className="size-5" />
          </IconButton>
          <div className="ml-auto flex items-center gap-2">
            {esAdmin && <SelectorUsuario />}
            <IconButton label={tema === 'dark' ? 'Usar tema claro' : 'Usar tema oscuro'} onClick={alternar}>
              {tema === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />}
            </IconButton>
            <MenuSesion />
          </div>
        </header>

        <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-6 sm:px-6 lg:py-8">
          <Suspense fallback={<Skeleton className="h-96 w-full" />}>
            <Outlet />
          </Suspense>
        </main>
      </div>

      <Toaster theme={tema} position="top-right" richColors closeButton />
    </div>
  )
}

function SelectorUsuario() {
  const { usuario, usuarios, seleccionar } = useUsuarioActivo()
  if (!usuario) return null

  return (
    <label className="flex items-center gap-2 rounded-xl border border-border bg-surface py-1 pr-1 pl-1.5 shadow-sm">
      <span className="flex size-7 items-center justify-center rounded-full bg-primary-soft text-[11px] font-semibold text-primary" aria-hidden>
        {iniciales(usuario.nombre)}
      </span>
      <span className="sr-only">Usuario activo</span>
      <select value={usuario.id} onChange={(e) => seleccionar(Number(e.target.value))} className="max-w-44 cursor-pointer truncate bg-transparent pr-1 text-sm font-medium text-fg focus:outline-none">
        {usuarios.map((u) => (
          <option key={u.id} value={u.id}>
            {u.nombre}
          </option>
        ))}
      </select>
    </label>
  )
}

function MenuSesion() {
  const { sesion, esAdmin, logout } = useAuth()
  const { data: misUsuarios } = useMisUsuariosFinancieros()
  const navigate = useNavigate()
  const location = useLocation()
  const [cerrando, setCerrando] = useState(false)
  if (!sesion) return null

  const usuarioActivo = misUsuarios?.usuarios.find((u) => u.id === misUsuarios.usuarioActivoId)
  const puedeCambiarUsuario = (misUsuarios?.usuarios.length ?? 0) > 1

  const cerrarSesion = async () => {
    setCerrando(true)
    try {
      await logout()
    } catch (error) {
      toast.error(mensajeDeError(error))
    } finally {
      setCerrando(false)
      navigate('/login', { replace: true })
    }
  }

  return (
    <div className="flex items-center gap-2 border-l border-border pl-3">
      <span className="flex size-8 items-center justify-center rounded-full bg-primary-soft text-xs font-semibold text-primary" aria-hidden>
        {iniciales(nombreCompleto(sesion))}
      </span>
      <div className="hidden leading-tight sm:block">
        <p className="max-w-40 truncate text-sm font-medium">{nombreCompleto(sesion)}</p>
        <p className="max-w-40 truncate text-xs text-fg-muted">
          {etiquetaRol[esAdmin ? 'Admin' : 'User']}
          {usuarioActivo && puedeCambiarUsuario ? ` · ${usuarioActivo.nombre}` : ''}
        </p>
      </div>
      {puedeCambiarUsuario && (
        <IconButton
          label={usuarioActivo ? `Cambiar de usuario (actual: ${usuarioActivo.nombre})` : 'Seleccionar usuario'}
          onClick={() => navigate('/seleccionar-usuario', { state: { from: `${location.pathname}${location.search}` } })}
        >
          <ArrowLeftRight className="size-5" />
        </IconButton>
      )}
      <IconButton label="Cerrar sesión" onClick={cerrarSesion} disabled={cerrando}>
        <LogOut className="size-5" />
      </IconButton>
    </div>
  )
}
