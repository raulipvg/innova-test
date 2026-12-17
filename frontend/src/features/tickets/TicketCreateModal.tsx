import { Alert, Form, Input, Modal, Select, Typography } from 'antd'
import { useRef, useState } from 'react'
import { getErrorMessage, getProblem } from '../../api/apiClient'
import { ticketsApi } from '../../api/ticketsApi'
import type { TicketPriority } from '../../api/tickets.types'

interface FormValues {
  title: string
  description: string
  priority: TicketPriority
}

const priorities: { value: TicketPriority; label: string }[] = [
  { value: 'Low', label: 'Baja' },
  { value: 'Medium', label: 'Media' },
  { value: 'High', label: 'Alta' },
  { value: 'Critical', label: 'Crítica' },
]

interface TicketCreateModalProps {
  open: boolean
  onCancel: () => void
  onCreated: (id: string) => void
}

export function TicketCreateModal({ open, onCancel, onCreated }: TicketCreateModalProps) {
  const [form] = Form.useForm<FormValues>()
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const submitting = useRef(false)

  async function submit(values: FormValues) {
    if (submitting.current) return
    submitting.current = true
    setLoading(true)
    setError('')
    try {
      const ticket = await ticketsApi.create({
        title: values.title.trim(),
        description: values.description.trim(),
        priority: values.priority,
      })
      onCreated(ticket.id)
    } catch (reason) {
      const errors = getProblem(reason)?.errors ?? {}
      const fieldNames = new Set(['title', 'description', 'priority'])
      const mapped = Object.entries(errors).filter(([key]) => fieldNames.has(key))
      if (mapped.length) {
        form.setFields(mapped.map(([name, messages]) => ({ name: name as keyof FormValues, errors: messages })))
      }
      setError(mapped.length > 0 && mapped.length === Object.keys(errors).length ? '' : getErrorMessage(reason))
    } finally {
      submitting.current = false
      setLoading(false)
    }
  }

  return (
    <Modal
      title="Crear ticket"
      open={open}
      onCancel={() => {
        if (!submitting.current) onCancel()
      }}
      afterClose={() => setError('')}
      okText="Crear ticket"
      cancelText="Cancelar"
      okButtonProps={{ htmlType: 'submit', form: 'ticket-create-form' }}
      cancelButtonProps={{ disabled: loading }}
      confirmLoading={loading}
      closable={{ disabled: loading }}
      keyboard={!loading}
      mask={{ closable: false }}
      destroyOnHidden
    >
      <Typography.Paragraph>Describe el problema para que el equipo pueda ayudarte.</Typography.Paragraph>
      {error && <Alert type="error" showIcon title={error} />}
      <Form
        id="ticket-create-form"
        form={form}
        layout="vertical"
        onFinish={submit}
        requiredMark="optional"
        disabled={loading}
        scrollToFirstError={{ focus: true }}
        clearOnDestroy
      >
        <Form.Item
          name="title"
          label="Título"
          required
          rules={[{ validator: (_, value: string | undefined) => {
            const length = (value ?? '').trim().length
            return length >= 5 && length <= 120 ? Promise.resolve() : Promise.reject(new Error('Escribe entre 5 y 120 caracteres.'))
          } }]}
        >
          <Input maxLength={120} showCount placeholder="Ej. No puedo acceder a la VPN" />
        </Form.Item>
        <Form.Item
          name="description"
          label="Descripción"
          required
          rules={[{ validator: (_, value: string | undefined) => {
            const length = (value ?? '').trim().length
            return length >= 10 && length <= 2000 ? Promise.resolve() : Promise.reject(new Error('Escribe entre 10 y 2000 caracteres.'))
          } }]}
        >
          <Input.TextArea rows={6} maxLength={2000} showCount placeholder="Cuéntanos qué ocurre y qué pasos has probado." />
        </Form.Item>
        <Form.Item name="priority" label="Prioridad" rules={[{ required: true, message: 'Selecciona una prioridad.' }]}>
          <Select placeholder="Selecciona una prioridad" options={priorities} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
