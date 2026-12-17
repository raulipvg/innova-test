import { apiClient } from './apiClient'
import type {
  Comment,
  TicketDetails,
  TicketFilters,
  TicketPage,
  TicketPriority,
  TicketStatus,
} from './tickets.types'

export const ticketsApi = {
  async list(filters: TicketFilters, signal?: AbortSignal) {
    const { data } = await apiClient.get<TicketPage>('/tickets', { params: filters, signal })
    return data
  },
  async get(id: string, signal?: AbortSignal) {
    const { data } = await apiClient.get<TicketDetails>(`/tickets/${id}`, { signal })
    return data
  },
  async create(input: { title: string; description: string; priority: TicketPriority }) {
    const { data } = await apiClient.post<TicketDetails>('/tickets', input)
    return data
  },
  async update(id: string, input: { title: string; description: string; priority: TicketPriority }) {
    const { data } = await apiClient.put<TicketDetails>(`/tickets/${id}`, input)
    return data
  },
  async changeStatus(id: string, status: TicketStatus) {
    const { data } = await apiClient.patch<TicketDetails>(`/tickets/${id}/status`, { status })
    return data
  },
  async comments(id: string, signal?: AbortSignal) {
    const { data } = await apiClient.get<Comment[]>(`/tickets/${id}/comments`, { signal })
    return data
  },
  async addComment(id: string, text: string) {
    const { data } = await apiClient.post<Comment>(`/tickets/${id}/comments`, { text })
    return data
  },
}
