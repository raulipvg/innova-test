export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical'
export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed'

export interface TicketListItem {
  id: string
  title: string
  priority: TicketPriority
  status: TicketStatus
  createdAt: string
}

export interface TicketDetails extends TicketListItem {
  description: string
  updatedAt: string
  createdBy: string
}

export interface Comment {
  id: string
  ticketId: string
  text: string
  createdAt: string
  createdBy: string
}

export interface TicketPage {
  items: TicketListItem[]
  page: number
  pageSize: number
  totalCount: number
}

export interface TicketFilters {
  status?: TicketStatus
  priority?: TicketPriority
  q?: string
  page: number
  pageSize: number
}

export interface ApiProblem {
  title?: string
  detail?: string
  status?: number
  traceId?: string
  errors?: Record<string, string[]>
}
