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

/* Pantallas sin barra lateral (< lg): pestañas inferiores con las secciones de uso diario; el resto está en «Más». */
const pestanasUsuario: ItemNavegacion[] = [
  { to: '/mi-resumen', label: 'Resumen', icon: LayoutDashboard },
  { to: '/mis-finanzas', label: 'Movimientos', icon: PiggyBank },
  { to: '/mis-cortes', label: 'Cortes', icon: CalendarCheck },
]

const pestanasAdmin: ItemNavegacion[] = [
  { to: '/', label: 'Resumen', icon: LayoutDashboard },
  { to: '/transacciones', label: 'Transacciones', icon: ArrowLeftRight },
  { to: '/cortes', label: 'Cortes', icon: CalendarCheck },
]

const ID_MENU = 'menu-principal'

export function AppLayout() {
  const [menuAbierto, setMenuAbierto] = useState(false)
  const { tema, alternar } = useTheme()
  const { esAdmin } = useAuth()

  return (
    <div className="min-h-screen lg:grid lg:grid-cols-[16rem_1fr]">
      <aside
        id={ID_MENU}
        className={cn(
          'no-print pt-safe fixed inset-y-0 left-0 z-40 flex w-64 flex-col border-r border-border bg-bg transition-transform lg:sticky lg:top-0 lg:h-screen lg:translate-x-0',
          menuAbierto ? 'translate-x-0 shadow-overlay' : '-translate-x-full',
        )}
      >
        <div className="flex h-16 items-center justify-between px-5">
          <div className="flex items-center gap-2.5">
            <img src="/favicon.svg" alt="" className="size-8" />
            <p className="text-base font-semibold">Finora</p>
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
                <p className="caption px-3 pb-1.5 text-fg-muted">{seccion.titulo}</p>
                <ul className="space-y-0.5">
                  {seccion.items.map(({ to, label, icon: Icono }) => (
                    <li key={to}>
                      <NavLink
                        to={to}
                        end={to === '/' || to === '/admin/users'}
                        onClick={() => setMenuAbierto(false)}
                        className={({ isActive }) =>
                          cn(
                            'flex items-center gap-3 rounded-full px-3 py-2 text-sm transition-colors max-lg:min-h-11',
                            isActive ? 'bg-primary font-semibold text-primary-fg' : 'text-fg hover:bg-surface-muted',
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

        <AccionesDeCuenta onAccion={() => setMenuAbierto(false)} />
      </aside>

      {menuAbierto && <div className="fixed inset-0 z-30 bg-black/40 lg:hidden" onClick={() => setMenuAbierto(false)} aria-hidden />}

      <div className="flex min-w-0 flex-col">
        <header className="no-print pt-safe sticky top-0 z-20 flex h-[calc(4rem+env(safe-area-inset-top))] items-center gap-3 border-b border-border bg-bg/80 px-4 backdrop-blur-md sm:px-6">
          <MarcaMovil />
          <div className="ml-auto flex items-center gap-2">
            {esAdmin && <SelectorUsuario />}
            <IconButton label={tema === 'dark' ? 'Usar tema claro' : 'Usar tema oscuro'} onClick={alternar}>
              {tema === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />}
            </IconButton>
            <MenuSesion />
          </div>
        </header>

        {/* En pantallas sin barra lateral el contenido deja libre el espacio de las pestañas y del botón flotante. */}
        <main className="mx-auto w-full max-w-[1440px] flex-1 px-4 py-8 pb-[calc(8.5rem+env(safe-area-inset-bottom))] sm:px-6 lg:px-10 lg:py-12">
          <Suspense fallback={<Skeleton className="h-96 w-full" />}>
            <Outlet />
          </Suspense>
        </main>
      </div>

      <BarraDePestanas menuAbierto={menuAbierto} onMas={() => setMenuAbierto(true)} />

      {/* En móvil (< 600 px) los avisos ocupan el ancho superior: se apartan de la barra de estado del teléfono. */}
      <Toaster theme={tema} position="top-right" richColors closeButton mobileOffset={{ top: 'calc(env(safe-area-inset-top) + 16px)' }} />
    </div>
  )
}

/** Logotipo y usuario financiero activo: en pantallas sin barra lateral siempre se ve con quién se opera. */
function MarcaMovil() {
  const { data } = useMisUsuariosFinancieros()
  const usuarioActivo = data?.usuarios.find((u) => u.id === data.usuarioActivoId)

  return (
    <div className="flex min-w-0 items-center gap-2.5 lg:hidden">
      <img src="/favicon.svg" alt="" className="size-8 shrink-0" />
      <div className="min-w-0 leading-tight">
        <p className="text-base font-semibold">Finora</p>
        {usuarioActivo && (
          <p className="truncate text-xs text-fg-muted">
            <span className="sr-only">Usuario financiero activo: </span>
            {usuarioActivo.nombre}
          </p>
        )}
      </div>
    </div>
  )
}

function BarraDePestanas({ menuAbierto, onMas }: { menuAbierto: boolean; onMas: () => void }) {
  const { esAdmin } = useAuth()
  const { pathname } = useLocation()
  const pestanas = esAdmin ? pestanasAdmin : pestanasUsuario
  const enUnaPestana = pestanas.some(({ to }) => (to === '/' ? pathname === '/' : pathname === to || pathname.startsWith(`${to}/`)))

  return (
    <nav aria-label="Secciones" className="no-print pb-safe fixed inset-x-0 bottom-0 z-20 border-t border-border bg-bg/80 backdrop-blur-md lg:hidden">
      <ul className="mx-auto flex h-16 max-w-lg">
        {pestanas.map(({ to, label, icon }) => (
          <li key={to} className="flex-1">
            <NavLink to={to} end={to === '/'} className={clasePestana}>
              {({ isActive }) => <ContenidoPestana icon={icon} label={label} activa={isActive} />}
            </NavLink>
          </li>
        ))}
        <li className="flex-1">
          <button type="button" onClick={onMas} aria-expanded={menuAbierto} aria-controls={ID_MENU} className={clasePestana}>
            <ContenidoPestana icon={Menu} label="Más" activa={menuAbierto || !enUnaPestana} />
          </button>
        </li>
      </ul>
    </nav>
  )
}

const clasePestana =
  'flex h-full w-full cursor-pointer flex-col items-center justify-center gap-1 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-primary'

/* El azul solo rellena el indicador de la pestaña activa, como en la barra lateral; el texto nunca es azul. */
function ContenidoPestana({ icon: Icono, label, activa }: { icon: LucideIcon; label: string; activa: boolean }) {
  return (
    <>
      <span className={cn('flex h-7 w-14 items-center justify-center rounded-full transition-colors', activa ? 'bg-primary text-primary-fg' : 'text-fg-muted')}>
        <Icono className="size-5" aria-hidden />
      </span>
      <span className={cn('text-xs', activa ? 'font-semibold text-fg' : 'text-fg-muted')}>{label}</span>
    </>
  )
}

function useCerrarSesion() {
  const { logout } = useAuth()
  const navigate = useNavigate()
  const [cerrando, setCerrando] = useState(false)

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

  return { cerrando, cerrarSesion }
}

function useIrASeleccionDeUsuario() {
  const navigate = useNavigate()
  const location = useLocation()
  return () => navigate('/seleccionar-usuario', { state: { from: `${location.pathname}${location.search}` } })
}

/** Pie de «Más» en pantallas sin barra lateral: cuenta, cambio de usuario y cierre de sesión. */
function AccionesDeCuenta({ onAccion }: { onAccion: () => void }) {
  const { sesion, esAdmin } = useAuth()
  const { data: misUsuarios } = useMisUsuariosFinancieros()
  const { cerrando, cerrarSesion } = useCerrarSesion()
  const irASeleccion = useIrASeleccionDeUsuario()
  if (!sesion) return null

  const usuarioActivo = misUsuarios?.usuarios.find((u) => u.id === misUsuarios.usuarioActivoId)
  const puedeCambiarUsuario = (misUsuarios?.usuarios.length ?? 0) > 1
  const claseAccion =
    'flex min-h-11 w-full cursor-pointer items-center gap-3 rounded-full px-3 py-2 text-left text-sm text-fg transition-colors hover:bg-surface-muted disabled:cursor-wait disabled:opacity-60'

  return (
    <div className="border-t border-border px-3 pt-3 pb-[calc(0.75rem+env(safe-area-inset-bottom))] lg:hidden">
      <div className="flex items-center gap-3 px-3 pb-2">
        <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-surface-muted text-xs font-semibold text-fg" aria-hidden>
          {iniciales(nombreCompleto(sesion))}
        </span>
        <div className="min-w-0 leading-tight">
          <p className="truncate text-sm font-medium">{nombreCompleto(sesion)}</p>
          <p className="truncate text-xs text-fg-muted">
            {etiquetaRol[esAdmin ? 'Admin' : 'User']}
            {usuarioActivo ? ` · ${usuarioActivo.nombre}` : ''}
          </p>
        </div>
      </div>
      <ul className="space-y-0.5">
        {puedeCambiarUsuario && (
          <li>
            <button
              type="button"
              className={claseAccion}
              onClick={() => {
                onAccion()
                irASeleccion()
              }}
            >
              <ArrowLeftRight className="size-4.5" aria-hidden />
              Cambiar de usuario
            </button>
          </li>
        )}
        <li>
          <button type="button" className={claseAccion} onClick={() => void cerrarSesion()} disabled={cerrando}>
            <LogOut className="size-4.5" aria-hidden />
            {cerrando ? 'Cerrando sesión…' : 'Cerrar sesión'}
          </button>
        </li>
      </ul>
    </div>
  )
}

function SelectorUsuario() {
  const { usuario, usuarios, seleccionar } = useUsuarioActivo()
  if (!usuario) return null

  return (
    <label className="flex items-center gap-2 rounded-full border border-border bg-surface py-1 pr-3 pl-1">
      <span className="flex size-7 items-center justify-center rounded-full bg-surface-muted text-[11px] font-semibold text-fg" aria-hidden>
        {iniciales(usuario.nombre)}
      </span>
      <span className="sr-only">Usuario activo</span>
      <select value={usuario.id} onChange={(e) => seleccionar(Number(e.target.value))} className="max-w-44 cursor-pointer truncate bg-transparent pr-1 text-sm text-fg focus-visible:outline-2 focus-visible:outline-primary">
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
  const { sesion, esAdmin } = useAuth()
  const { data: misUsuarios } = useMisUsuariosFinancieros()
  const { cerrando, cerrarSesion } = useCerrarSesion()
  const irASeleccion = useIrASeleccionDeUsuario()
  if (!sesion) return null

  const usuarioActivo = misUsuarios?.usuarios.find((u) => u.id === misUsuarios.usuarioActivoId)
  const puedeCambiarUsuario = (misUsuarios?.usuarios.length ?? 0) > 1

  // En pantallas sin barra lateral, cambiar de usuario y cerrar sesión están en «Más».
  return (
    <div className="flex items-center gap-2 border-l border-border pl-3">
      <span className="flex size-8 items-center justify-center rounded-full bg-surface-muted text-xs font-semibold text-fg" aria-hidden>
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
          onClick={irASeleccion}
          className="max-lg:hidden"
        >
          <ArrowLeftRight className="size-5" />
        </IconButton>
      )}
      <IconButton label="Cerrar sesión" onClick={cerrarSesion} disabled={cerrando} className="max-lg:hidden">
        <LogOut className="size-5" />
      </IconButton>
    </div>
  )
}
