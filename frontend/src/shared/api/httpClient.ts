/** Respuesta de error RFC 7807 que devuelve la API (ProblemDetails / ValidationProblemDetails). */
export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  code?: string
  errors?: Record<string, string[]>
}

const MENSAJES_POR_ESTADO: Record<number, string> = {
  401: 'Su sesión expiró o no ha iniciado sesión.',
  403: 'No tiene permisos para realizar esta acción.',
  404: 'El recurso solicitado no existe.',
  429: 'Demasiadas solicitudes. Espere un momento e intente de nuevo.',
}

export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? primerErrorDeValidacion(problem) ?? MENSAJES_POR_ESTADO[status] ?? problem.title ?? 'Ocurrió un error inesperado.')
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }

  get code(): string | undefined {
    return this.problem.code
  }

  get fieldErrors(): Record<string, string[]> {
    return this.problem.errors ?? {}
  }
}

function primerErrorDeValidacion(problem: ProblemDetails): string | undefined {
  return Object.values(problem.errors ?? {})[0]?.[0]
}

const BASE_URL: string = import.meta.env.VITE_API_URL ?? '/api'
const CABECERA_CSRF = 'X-XSRF-TOKEN'
const METODOS_SEGUROS = new Set(['GET', 'HEAD', 'OPTIONS'])

type QueryValue = string | number | boolean | null | undefined
export type QueryParams = Record<string, QueryValue>

export function toQueryString(params: QueryParams = {}): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      search.append(key, String(value))
    }
  }
  const query = search.toString()
  return query ? `?${query}` : ''
}

/*
 * La sesión viaja en una cookie HttpOnly que el navegador envía sola (credentials: 'include'); el frontend nunca
 * la lee ni guarda tokens de autenticación. El token anti-CSRF solo se mantiene en memoria y se envía en las
 * solicitudes que modifican estado.
 */
let tokenCsrf: string | null = null
let tokenCsrfPendiente: Promise<string> | null = null
let alExpirarSesion: (() => void) | null = null

/** Registra qué hacer cuando la API responde 401 fuera de los endpoints de autenticación (sesión expirada o revocada). */
export function onSesionExpirada(handler: (() => void) | null) {
  alExpirarSesion = handler
}

function obtenerTokenCsrf(): Promise<string> {
  if (tokenCsrf) return Promise.resolve(tokenCsrf)

  tokenCsrfPendiente ??= fetch(`${BASE_URL}/auth/csrf`, { credentials: 'include' })
    .then(async (response) => {
      if (!response.ok) throw new ApiError(response.status, { title: 'No se pudo preparar la solicitud segura.' })
      const { token } = (await response.json()) as { token: string }
      tokenCsrf = token
      return token
    })
    .finally(() => {
      tokenCsrfPendiente = null
    })

  return tokenCsrfPendiente
}

async function request<T>(method: string, path: string, body?: unknown, reintentarCsrf = true): Promise<T> {
  const modificaEstado = !METODOS_SEGUROS.has(method)
  let response: Response
  try {
    const headers: Record<string, string> = {}
    if (body !== undefined) headers['Content-Type'] = 'application/json'
    if (modificaEstado) headers[CABECERA_CSRF] = await obtenerTokenCsrf()

    response = await fetch(`${BASE_URL}${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      credentials: 'include',
    })
  } catch (error) {
    if (error instanceof ApiError) throw error
    throw new ApiError(0, { title: 'No se pudo conectar con el servidor. Verifique que la API esté en ejecución.' })
  }

  // El token anti-CSRF está ligado a la identidad: se descarta al iniciar o cerrar sesión.
  if (path === '/auth/login' || path === '/auth/logout') tokenCsrf = null

  if (!response.ok) {
    const problem = (await response.json().catch(() => ({ title: response.statusText }))) as ProblemDetails

    if (modificaEstado && reintentarCsrf && response.status === 400 && problem.code === 'auth.csrf_invalido') {
      tokenCsrf = null
      return request<T>(method, path, body, false)
    }

    if (response.status === 401 && !path.startsWith('/auth/')) alExpirarSesion?.()

    throw new ApiError(response.status, problem)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const http = {
  get: <T>(path: string, params?: QueryParams) => request<T>('GET', `${path}${toQueryString(params)}`),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, body ?? {}),
  put: <T>(path: string, body: unknown) => request<T>('PUT', path, body),
  patch: <T = void>(path: string, body?: unknown) => request<T>('PATCH', path, body),
  delete: (path: string) => request<void>('DELETE', path),
}

export function mensajeDeError(error: unknown): string {
  return error instanceof Error ? error.message : 'Ocurrió un error inesperado.'
}
