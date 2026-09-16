import { createBrowserRouter } from 'react-router'
import { AdminRoute } from '@/features/auth/components/AdminRoute'
import { ProtectedRoute } from '@/features/auth/components/ProtectedRoute'
import { catalogosConfig } from '@/features/catalogos/catalogosConfig'
import { UsuarioFinancieroRoute } from '@/features/mis-finanzas/components/UsuarioFinancieroRoute'
import { AppLayout } from './layout/AppLayout'
import { NotFoundPage } from './NotFoundPage'

/**
 * Cada página se carga bajo demanda para reducir el tamaño inicial del bundle.
 * ProtectedRoute, UsuarioFinancieroRoute y AdminRoute solo mejoran la experiencia: la API aplica la autorización real (401/403/404/409).
 */
export const router = createBrowserRouter([
  { path: '/login', lazy: () => import('@/features/auth/pages/LoginPage').then((m) => ({ Component: m.LoginPage })) },
  {
    element: <ProtectedRoute />,
    children: [
      // Cuenta con varios usuarios financieros: elige con cuál opera antes de ver cualquier dato.
      {
        path: '/seleccionar-usuario',
        lazy: () => import('@/features/mis-finanzas/pages/SeleccionarUsuarioPage').then((m) => ({ Component: m.SeleccionarUsuarioPage })),
      },
      {
        element: <UsuarioFinancieroRoute />,
        children: [
          {
            path: '/',
            element: <AppLayout />,
            children: [
              // Cualquier cuenta: los datos propios del usuario de la sesión y los catálogos (globales + personales).
              { path: 'mi-resumen', lazy: () => import('@/features/mis-finanzas/pages/MiResumenPage').then((m) => ({ Component: m.MiResumenPage })) },
              { path: 'mis-finanzas', lazy: () => import('@/features/mis-finanzas/pages/MisFinanzasPage').then((m) => ({ Component: m.MisFinanzasPage })) },
              { path: 'mis-cortes', lazy: () => import('@/features/mis-finanzas/pages/MisCortesPage').then((m) => ({ Component: m.MisCortesPage })) },
              { path: 'profile', lazy: () => import('@/features/profile/pages/MyProfilePage').then((m) => ({ Component: m.MyProfilePage })) },
              { path: 'catalogos/egresos', lazy: () => import('@/features/egresos/EgresosPage').then((m) => ({ Component: m.EgresosPage })) },
              { path: 'catalogos/ingresos', lazy: () => import('@/features/ingresos/IngresosPage').then((m) => ({ Component: m.IngresosPage })) },
              ...(
                [
                  ['catalogos/tipos-egreso', catalogosConfig.tiposEgreso],
                  ['catalogos/tipos-ingreso', catalogosConfig.tiposIngreso],
                  ['catalogos/renglones', catalogosConfig.renglones],
                  ['catalogos/tipos-pago', catalogosConfig.tiposPago],
                ] as const
              ).map(([path, config]) => ({
                path,
                lazy: () =>
                  import('@/features/catalogos/CatalogoSimplePage').then(({ CatalogoSimplePage }) => ({
                    Component: () => <CatalogoSimplePage key={config.ruta} config={config} />,
                  })),
              })),
              {
                element: <AdminRoute />,
                children: [
                  { index: true, lazy: () => import('@/features/dashboard/DashboardPage').then((m) => ({ Component: m.DashboardPage })) },
                  { path: 'transacciones', lazy: () => import('@/features/transacciones/TransaccionesPage').then((m) => ({ Component: m.TransaccionesPage })) },
                  { path: 'cortes', lazy: () => import('@/features/cortes/CortesPage').then((m) => ({ Component: m.CortesPage })) },
                  { path: 'reportes/cortes', lazy: () => import('@/features/cortes/ReporteCortesPage').then((m) => ({ Component: m.ReporteCortesPage })) },
                  { path: 'usuarios', lazy: () => import('@/features/usuarios/UsuariosPage').then((m) => ({ Component: m.UsuariosPage })) },
                  { path: 'admin/users', lazy: () => import('@/features/admin/users/pages/UsersPage').then((m) => ({ Component: m.UsersPage })) },
                  { path: 'admin/users/new', lazy: () => import('@/features/admin/users/pages/CreateUserPage').then((m) => ({ Component: m.CreateUserPage })) },
                  { path: 'admin/users/:id', lazy: () => import('@/features/admin/users/pages/UserDetailPage').then((m) => ({ Component: m.UserDetailPage })) },
                  { path: 'admin/users/:id/edit', lazy: () => import('@/features/admin/users/pages/EditUserPage').then((m) => ({ Component: m.EditUserPage })) },
                ],
              },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
])
