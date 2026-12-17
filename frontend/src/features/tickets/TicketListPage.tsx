import { EyeOutlined, PlusOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Pagination, Space, Table, Tag, theme, Tooltip, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { getErrorMessage, getProblem } from '../../api/apiClient'
import { ticketsApi } from '../../api/ticketsApi'
import type { TicketListItem } from '../../api/tickets.types'
import { RequestFeedback } from '../../components/RequestFeedback'
import { formatDate, priorityColor, priorityLabel, statusColor, statusLabel, ticketStatusAction } from '../../utils'
import { TicketCreateModal } from './TicketCreateModal'
import { TicketFilters } from './filters/TicketFilters'
import { useTicketFilters } from './filters/useTicketFilters'

export function TicketListPage() {
  const { token } = theme.useToken()
  const location = useLocation()
  const navigate = useNavigate()
  const { filters, draft, setDraft, update, updatePage, clear } = useTicketFilters()
  const [items, setItems] = useState<TicketListItem[]>([])
  const [totalCount, setTotalCount] = useState(0)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [statusError, setStatusError] = useState('')
  const [lastPage, setLastPage] = useState(1)
  const [listRefresh, setListRefresh] = useState(0)
  const [statusLoadingIds, setStatusLoadingIds] = useState<Set<string>>(() => new Set())
  const [createOpen, setCreateOpen] = useState(false)

  function openCreateModal() {
    setCreateOpen(true)
  }

  function openCreatedTicket(id: string) {
    setCreateOpen(false)
    navigate(`/tickets/${id}`, { state: { from: `${location.pathname}${location.search}` } })
  }

  async function advanceStatus(ticket: TicketListItem) {
    const action = ticketStatusAction[ticket.status]
    if (!action || statusLoadingIds.has(ticket.id)) return

    setStatusError('')
    setStatusLoadingIds((ids) => new Set(ids).add(ticket.id))
    try {
      const updated = await ticketsApi.changeStatus(ticket.id, action.nextStatus)
      if (filters.status) {
        setListRefresh((refresh) => refresh + 1)
      } else {
        setItems((current) => current.map((item) => item.id === ticket.id ? { ...item, status: updated.status } : item))
      }
    } catch (reason) {
      setStatusError(getErrorMessage(reason))
      if (getProblem(reason)?.status === 409) setListRefresh((refresh) => refresh + 1)
    } finally {
      setStatusLoadingIds((ids) => {
        const next = new Set(ids)
        next.delete(ticket.id)
        return next
      })
    }
  }

  function renderTicketActions(ticket: TicketListItem) {
    const action = ticketStatusAction[ticket.status]

    return (
      <Space size={4} wrap>
        <Tooltip title="Ver detalle">
          <Button
            type="text"
            aria-label={`Ver detalle: ${ticket.title}`}
            icon={<EyeOutlined />}
            onClick={() => navigate(`/tickets/${ticket.id}`, { state: { from: `${location.pathname}${location.search}` } })}
          />
        </Tooltip>
        {action && (
          <Tooltip title={action.label}>
            <Button
              color={action.color}
              variant="text"
              style={action.color === 'default' ? { color: token.colorTextTertiary } : undefined}
              aria-label={`${action.label}: ${ticket.title}`}
              icon={action.icon}
              loading={statusLoadingIds.has(ticket.id)}
              onClick={() => advanceStatus(ticket)}
            />
          </Tooltip>
        )}
      </Space>
    )
  }

  const columns: TableColumnsType<TicketListItem> = [
    {
      title: 'Ticket',
      dataIndex: 'title',
      render: (_, ticket) => (
        <Link
          className="ticket-title-link"
          to={`/tickets/${ticket.id}`}
          state={{ from: `${location.pathname}${location.search}` }}
        >
          {ticket.title}
        </Link>
      ),
    },
    { title: 'Prioridad', dataIndex: 'priority', render: (value: TicketListItem['priority']) => <Tag color={priorityColor[value]}>{priorityLabel[value]}</Tag> },
    { title: 'Estado', dataIndex: 'status', render: (value: TicketListItem['status']) => <Tag color={statusColor[value]}>{statusLabel[value]}</Tag> },
    { title: 'Creado', dataIndex: 'createdAt', render: (value: string) => formatDate(value) },
    { title: 'Acciones', key: 'actions', align: 'right', width: 128, render: (_, ticket) => renderTicketActions(ticket) },
  ]

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setError('')
    ticketsApi.list(filters, controller.signal)
      .then((result) => {
        setItems(result.items)
        setTotalCount(result.totalCount)
        setLastPage(Math.max(1, Math.ceil(result.totalCount / result.pageSize)))
      })
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setError(getErrorMessage(reason))
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
  }, [filters, listRefresh])

  const hasFilters = Boolean(filters.status || filters.priority || filters.q)
  const outOfRange = totalCount > 0 && filters.page > lastPage

  return (
    <section className="page" aria-labelledby="tickets-heading">
      <div className="page-heading">
        <div>
          <Typography.Title id="tickets-heading" level={1}>Tickets de soporte</Typography.Title>
          <Typography.Paragraph>Encuentra incidencias, revisa su estado y da seguimiento.</Typography.Paragraph>
        </div>
        <Button type="primary" size="large" icon={<PlusOutlined />} aria-haspopup="dialog" onClick={openCreateModal}>Nuevo ticket</Button>
      </div>

      <div className="surface">
        <TicketFilters
          status={filters.status}
          priority={filters.priority}
          query={draft}
          onStatus={(value) => update('status', value)}
          onPriority={(value) => update('priority', value)}
          onQuery={setDraft}
          onClear={clear}
        />
        <RequestFeedback loading={loading} error={error} onRetry={() => update('page', filters.page)}>
          {statusError && <Alert className="form-error" type="error" showIcon message={statusError} role="alert" />}
          {outOfRange ? (
            <Alert
              type="info"
              showIcon
              message="No hay resultados en esta página."
              action={<Button size="small" onClick={() => update('page', 1)}>Ir a la primera página</Button>}
            />
          ) : items.length === 0 ? (
            <Alert
              type="info"
              showIcon
              message={hasFilters ? 'No encontramos tickets con estos filtros.' : 'Todavía no hay tickets.'}
              action={hasFilters
                ? <Button size="small" onClick={clear}>Limpiar filtros</Button>
                : <Button size="small" aria-haspopup="dialog" onClick={openCreateModal}>Crear ticket</Button>}
            />
          ) : (
            <>
              <div className="ticket-table">
                <Table<TicketListItem>
                  rowKey="id"
                  columns={columns}
                  dataSource={items}
                  pagination={false}
                  scroll={{ x: 768 }}
                />
              </div>
              <div className="ticket-cards">
                {items.map((ticket) => (
                  <Card key={ticket.id} className="ticket-card" size="small">
                    <div className="ticket-card-heading">
                      <Link
                        className="ticket-title-link"
                        to={`/tickets/${ticket.id}`}
                        state={{ from: `${location.pathname}${location.search}` }}
                      >
                        {ticket.title}
                      </Link>
                      <Tag color={priorityColor[ticket.priority]}>{priorityLabel[ticket.priority]}</Tag>
                    </div>
                    <div className="ticket-card-meta">
                      <Tag color={statusColor[ticket.status]}>{statusLabel[ticket.status]}</Tag>
                      <span>Creado {formatDate(ticket.createdAt)}</span>
                    </div>
                    <div className="ticket-card-actions">{renderTicketActions(ticket)}</div>
                  </Card>
                ))}
              </div>
              <Pagination
                className="list-pagination"
                current={filters.page}
                pageSize={filters.pageSize}
                total={totalCount}
                showLessItems
                responsive
                showSizeChanger
                pageSizeOptions={[10, 20, 50, 100]}
                showTotal={(total) => `${total} tickets`}
                onChange={updatePage}
              />
            </>
          )}
        </RequestFeedback>
      </div>
      <TicketCreateModal open={createOpen} onCancel={() => setCreateOpen(false)} onCreated={openCreatedTicket} />
    </section>
  )
}
