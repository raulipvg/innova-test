import { lazy, Suspense } from 'react'
import { createBrowserRouter, Link, Navigate, RouterProvider } from 'react-router'
import { AppLayout } from './components/layout/AppLayout'

const TicketListPage = lazy(() => import('./features/tickets/TicketListPage').then((module) => ({ default: module.TicketListPage })))
const TicketDetailPage = lazy(() => import('./features/tickets/TicketDetailPage').then((module) => ({ default: module.TicketDetailPage })))
const RouteFallback = () => <div className="request-feedback" role="status">Cargando pantalla…</div>

const router = createBrowserRouter([
  {
    element: <AppLayout />,
    children: [
      { path: '/', element: <Navigate to="/tickets" replace /> },
      { path: '/tickets', element: <Suspense fallback={<RouteFallback />}><TicketListPage /></Suspense> },
      { path: '/tickets/:id', element: <Suspense fallback={<RouteFallback />}><TicketDetailPage /></Suspense> },
      { path: '*', element: <div className="page"><h1>Página no encontrada</h1><Link to="/tickets">Volver a tickets</Link></div> },
    ],
  },
])

export function App() {
  return <RouterProvider router={router} />
}
