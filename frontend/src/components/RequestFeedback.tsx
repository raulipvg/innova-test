import { Alert, Empty, Spin } from 'antd'
import type { ReactNode } from 'react'

interface Props {
  loading?: boolean
  error?: string
  empty?: boolean
  children?: ReactNode
  onRetry?: () => void
}

export function RequestFeedback({ loading, error, empty, children, onRetry }: Props) {
  if (loading) return <div className="request-feedback" role="status"><Spin tip="Cargando…" /></div>
  if (error) return <Alert type="error" showIcon message={error} action={onRetry && <button className="text-button" onClick={onRetry}>Reintentar</button>} />
  if (empty) return <Empty description="No hay resultados" />
  return children
}
