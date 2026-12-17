import axios from 'axios'
import { getAccessToken } from '../auth/accessToken'
import type { ApiProblem } from './tickets.types'

export const apiClient = axios.create({
  baseURL: '/api',
  headers: { Accept: 'application/json' },
})

apiClient.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

export function getProblem(error: unknown): ApiProblem | undefined {
  if (!axios.isAxiosError<ApiProblem>(error)) return undefined
  return error.response?.data
}

export function getErrorMessage(error: unknown) {
  const problem = getProblem(error)
  const status = axios.isAxiosError(error) ? error.response?.status : problem?.status
  if (status === 401) return 'La solicitud no está autorizada. Comprueba la configuración de autenticación.'
  if (status === 403) return 'No tienes permiso para realizar esta operación.'
  if (status === 404) return 'El ticket no existe o ya no está disponible.'
  return problem?.title ?? problem?.detail ?? 'No se pudo completar la solicitud. Inténtalo de nuevo.'
}
