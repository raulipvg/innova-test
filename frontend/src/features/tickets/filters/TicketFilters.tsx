import { ClearOutlined, SearchOutlined } from '@ant-design/icons'
import { Button, Input, Select, Space } from 'antd'
import type { TicketPriority, TicketStatus } from '../../../api/tickets.types'

const statuses: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed']
const priorities: TicketPriority[] = ['Low', 'Medium', 'High', 'Critical']

const statusLabels: Record<TicketStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En progreso',
  Resolved: 'Resuelto',
  Closed: 'Cerrado',
}

const priorityLabels: Record<TicketPriority, string> = {
  Low: 'Baja',
  Medium: 'Media',
  High: 'Alta',
  Critical: 'Crítica',
}

interface Props {
  status?: TicketStatus
  priority?: TicketPriority
  query: string
  onStatus: (value?: string) => void
  onPriority: (value?: string) => void
  onQuery: (value: string) => void
  onClear: () => void
}

export function TicketFilters({ status, priority, query, onStatus, onPriority, onQuery, onClear }: Props) {
  return (
    <Space wrap className="ticket-filters">
      <Select
        allowClear
        aria-label="Filtrar por estado"
        placeholder="Todos los estados"
        value={status}
        options={statuses.map((value) => ({ value, label: statusLabels[value] }))}
        onChange={onStatus}
        className="filter-select"
      />
      <Select
        allowClear
        aria-label="Filtrar por prioridad"
        placeholder="Todas las prioridades"
        value={priority}
        options={priorities.map((value) => ({ value, label: priorityLabels[value] }))}
        onChange={onPriority}
        className="filter-select"
      />
      <Input
        allowClear
        aria-label="Buscar tickets"
        prefix={<SearchOutlined />}
        placeholder="Buscar por el inicio del título o descripción"
        maxLength={200}
        value={query}
        onChange={(event) => onQuery(event.target.value)}
        className="search-input"
      />
      <Button icon={<ClearOutlined />} onClick={onClear}>Limpiar</Button>
    </Space>
  )
}
