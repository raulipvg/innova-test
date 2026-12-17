import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router'
import type { TicketFilters, TicketPriority, TicketStatus } from '../../../api/tickets.types'

export function useTicketFilters() {
  const [searchParams, setSearchParams] = useSearchParams()
  const status = searchParams.get('status') as TicketStatus | null
  const priority = searchParams.get('priority') as TicketPriority | null
  const query = searchParams.get('q') ?? ''
  const page = Math.max(1, Number(searchParams.get('page') || 1))
  const pageSize = Math.min(100, Math.max(1, Number(searchParams.get('pageSize') || 10)))
  const [draft, setDraft] = useState(query)
  const filters = useMemo<TicketFilters>(() => ({
    ...(status ? { status } : {}),
    ...(priority ? { priority } : {}),
    ...(query ? { q: query } : {}),
    page,
    pageSize,
  }), [page, pageSize, priority, query, status])

  useEffect(() => setDraft(query), [query])
  useEffect(() => {
    if (draft.trim() === query) return
    const timer = window.setTimeout(() => {
      setSearchParams((previous) => {
        const next = new URLSearchParams(previous)
        const value = draft.trim()
        if (value) next.set('q', value)
        else next.delete('q')
        next.delete('page')
        return next
      }, { replace: true })
    }, 300)
    return () => window.clearTimeout(timer)
  }, [draft, query, setSearchParams])

  function update(key: 'status' | 'priority' | 'page' | 'pageSize', value?: string | number) {
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous)
      if (value === undefined || value === '') next.delete(key)
      else next.set(key, String(value))
      if (key === 'status' || key === 'priority' || key === 'pageSize') next.delete('page')
      return next
    })
  }

  function updatePage(nextPage: number, nextPageSize: number) {
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous)
      next.set('page', String(nextPage))
      next.set('pageSize', String(nextPageSize))
      return next
    })
  }

  function clear() {
    setDraft('')
    setSearchParams({})
  }

  return { filters, draft, setDraft, update, updatePage, clear }
}
