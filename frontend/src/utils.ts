import { CheckCircleOutlined, LockOutlined, PlayCircleOutlined } from '@ant-design/icons'
import { createElement, type ReactNode } from 'react'
import dayjs from 'dayjs'
import 'dayjs/locale/es'
import type { TicketPriority, TicketStatus } from './api/tickets.types'

export function formatDate(value: string) {
  return dayjs(value).locale('es').format('D MMM YYYY, HH:mm')
}

export const statusLabel: Record<TicketStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En progreso',
  Resolved: 'Resuelto',
  Closed: 'Cerrado',
}

export const ticketStatusAction: Partial<Record<TicketStatus, {
  nextStatus: TicketStatus
  label: string
  color: 'blue' | 'green' | 'default'
  icon: ReactNode
}>> = {
  Open: { nextStatus: 'InProgress', label: 'Iniciar atención', color: 'blue', icon: createElement(PlayCircleOutlined) },
  InProgress: { nextStatus: 'Resolved', label: 'Marcar resuelto', color: 'green', icon: createElement(CheckCircleOutlined) },
  Resolved: { nextStatus: 'Closed', label: 'Cerrar ticket', color: 'default', icon: createElement(LockOutlined) },
}

export const priorityLabel: Record<TicketPriority, string> = {
  Low: 'Baja',
  Medium: 'Media',
  High: 'Alta',
  Critical: 'Crítica',
}

export const priorityColor: Record<TicketPriority, string> = {
  Low: 'blue',
  Medium: 'gold',
  High: 'orange',
  Critical: 'red',
}

export const statusColor: Record<TicketStatus, string> = {
  Open: 'blue',
  InProgress: 'processing',
  Resolved: 'green',
  Closed: 'default',
}
