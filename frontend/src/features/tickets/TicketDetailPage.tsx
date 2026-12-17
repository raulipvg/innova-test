import { ArrowLeftOutlined, SendOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Descriptions, Form, Input, Skeleton, Space, Tag, Typography } from 'antd'
import { useEffect, useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router'
import { getErrorMessage, getProblem } from '../../api/apiClient'
import { ticketsApi } from '../../api/ticketsApi'
import type { Comment, TicketDetails } from '../../api/tickets.types'
import { RequestFeedback } from '../../components/RequestFeedback'
import { formatDate, priorityColor, priorityLabel, statusColor, statusLabel, ticketStatusAction } from '../../utils'

export function TicketDetailPage() {
  const { id = '' } = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const [ticket, setTicket] = useState<TicketDetails>()
  const [ticketError, setTicketError] = useState('')
  const [ticketLoading, setTicketLoading] = useState(true)
  const [comments, setComments] = useState<Comment[]>([])
  const [commentsError, setCommentsError] = useState('')
  const [commentsLoading, setCommentsLoading] = useState(true)
  const [commentsRefresh, setCommentsRefresh] = useState(0)
  const [commentError, setCommentError] = useState('')
  const [commentLoading, setCommentLoading] = useState(false)
  const [statusError, setStatusError] = useState('')
  const [statusLoading, setStatusLoading] = useState(false)
  const [refresh, setRefresh] = useState(0)
  const [form] = Form.useForm<{ text: string }>()

  useEffect(() => {
    const controller = new AbortController()
    setTicketLoading(true)
    setTicketError('')
    ticketsApi.get(id, controller.signal)
      .then(setTicket)
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setTicketError(getErrorMessage(reason))
      })
      .finally(() => {
        if (!controller.signal.aborted) setTicketLoading(false)
      })
    return () => controller.abort()
  }, [id, refresh])

  useEffect(() => {
    const controller = new AbortController()
    setCommentsLoading(true)
    setCommentsError('')
    ticketsApi.comments(id, controller.signal)
      .then(setComments)
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) setCommentsError(getErrorMessage(reason))
      })
      .finally(() => {
        if (!controller.signal.aborted) setCommentsLoading(false)
      })
    return () => controller.abort()
  }, [commentsRefresh, id])

  async function addComment({ text }: { text: string }) {
    setCommentLoading(true)
    setCommentError('')
    try {
      const comment = await ticketsApi.addComment(id, text.trim())
      setComments((previous) => [...previous, comment])
      form.resetFields()
    } catch (reason) {
      const errors = getProblem(reason)?.errors ?? {}
      const mapped = errors.text
      if (mapped) form.setFields([{ name: 'text', errors: mapped }])
      setCommentError(mapped ? '' : getErrorMessage(reason))
    } finally {
      setCommentLoading(false)
    }
  }

  async function advanceStatus() {
    const action = ticket && ticketStatusAction[ticket.status]
    if (!action) return
    setStatusLoading(true)
    setStatusError('')
    try {
      setTicket(await ticketsApi.changeStatus(id, action.nextStatus))
    } catch (reason) {
      setStatusError(getErrorMessage(reason))
      if (getProblem(reason)?.status === 409) setRefresh((value) => value + 1)
    } finally {
      setStatusLoading(false)
    }
  }

  const backTo = location.state?.from ?? '/tickets'
  const statusAction = ticket && ticketStatusAction[ticket.status]

  return (
    <section className="page" aria-labelledby="detail-heading">
      <div className="page-heading">
        <div>
          <Button type="text" icon={<ArrowLeftOutlined />} onClick={() => navigate(backTo)}>Volver al listado</Button>
          <Typography.Title id="detail-heading" level={1}>Detalle del ticket</Typography.Title>
        </div>
      </div>

      {ticketError ? (
        <RequestFeedback error={ticketError} onRetry={() => setRefresh((value) => value + 1)}>
          <></>
        </RequestFeedback>
      ) : ticketLoading || !ticket ? (
        <div className="surface"><Skeleton active /></div>
      ) : (
        <>
          {statusError && <Alert className="form-error" type="error" showIcon message={statusError} role="alert" />}
          <div className="detail-grid">
            <Card className="surface">
              <div className="detail-ticket-heading">
                <div className="detail-ticket-summary">
                  <Typography.Title className="detail-ticket-title" level={3}>{ticket.title}</Typography.Title>
                  <Space wrap size={8}>
                    <Tag color={priorityColor[ticket.priority]}>{priorityLabel[ticket.priority]}</Tag>
                    <Tag color={statusColor[ticket.status]}>{statusLabel[ticket.status]}</Tag>
                  </Space>
                </div>
                {statusAction && (
                  <Button
                    color={statusAction.color}
                    variant="solid"
                    icon={statusAction.icon}
                    loading={statusLoading}
                    onClick={advanceStatus}
                  >
                    {statusAction.label}
                  </Button>
                )}
              </div>
              <Typography.Paragraph className="detail-description">{ticket.description}</Typography.Paragraph>
              <Descriptions
                size="small"
                column={1}
                items={[
                  { key: 'createdAt', label: 'Creado', children: formatDate(ticket.createdAt) },
                  { key: 'updatedAt', label: 'Actualizado', children: formatDate(ticket.updatedAt) },
                  { key: 'createdBy', label: 'Creado por', children: ticket.createdBy },
                ]}
              />
            </Card>

            <Card className="surface" title={`Comentarios (${comments.length})`}>
              <RequestFeedback loading={commentsLoading} error={commentsError} onRetry={() => setCommentsRefresh((value) => value + 1)}>
                {comments.length === 0 ? (
                  <Typography.Paragraph type="secondary">Todavía no hay comentarios.</Typography.Paragraph>
                ) : (
                  <div className="comments-list">
                    {comments.map((comment) => (
                      <article key={comment.id} className="comment">
                        <div className="comment-text">{comment.text}</div>
                        <div className="comment-meta">
                          <span>{comment.createdBy}</span>
                          <time dateTime={comment.createdAt}>{formatDate(comment.createdAt)}</time>
                        </div>
                      </article>
                    ))}
                  </div>
                )}
              </RequestFeedback>
              {commentError && <Alert className="form-error" type="error" showIcon message={commentError} role="alert" />}
              <Form form={form} layout="vertical" onFinish={addComment}>
                <Form.Item
                  name="text"
                  label="Agregar comentario"
                  rules={[{ validator: (_, value: string | undefined) => {
                    const length = (value ?? '').trim().length
                    return length >= 2 && length <= 1000 ? Promise.resolve() : Promise.reject(new Error('Escribe entre 2 y 1000 caracteres.'))
                  } }]}
                >
                  <Input.TextArea rows={3} maxLength={1000} showCount placeholder="Escribe una actualización…" />
                </Form.Item>
                <Button block type="primary" htmlType="submit" icon={<SendOutlined />} loading={commentLoading}>Enviar comentario</Button>
              </Form>
            </Card>
          </div>
        </>
      )}
    </section>
  )
}
