import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError, http, onSesionExpirada, usarTransporte } from './httpClient'
import { transporteWeb, type RespuestaTransporte, type SolicitudTransporte, type Transporte } from './transporte'

// El cliente fija la URL base al cargarse (VITE_API_URL o, si no existe, /api) y estas pruebas usan la ruta de la web.
// Se fija antes de importar el módulo porque el entorno puede traer otra: en Codemagic apunta a la API de la app.
vi.hoisted(() => {
  vi.stubEnv('VITE_API_URL', '/api')
})

type Llamada = SolicitudTransporte & { url: string }
type Responder = (llamada: Llamada) => RespuestaTransporte | Promise<RespuestaTransporte>

function respuesta(status: number, cuerpo?: unknown, statusText = ''): RespuestaTransporte {
  return {
    ok: status >= 200 && status < 300,
    status,
    statusText,
    json: vi.fn(async () => {
      if (cuerpo === undefined) throw new SyntaxError('Unexpected end of JSON input')
      return cuerpo
    }),
  }
}

const csrf = (token: string) => respuesta(200, { token })
const esCsrf = (llamada: Llamada) => llamada.url === '/api/auth/csrf'

/** Transporte simulado: registra cada solicitud y responde lo que indique la prueba (por defecto, un token CSRF). */
function instalarTransporte(responder: Responder, olvidarSesion?: () => Promise<void>) {
  const llamadas: Llamada[] = []
  let tokens = 0
  const transporte: Transporte = {
    enviar: async (url, solicitud) => {
      const llamada = { url, ...solicitud }
      llamadas.push(llamada)
      return esCsrf(llamada) ? csrf(`token-${++tokens}`) : responder(llamada)
    },
    olvidarSesion,
  }
  usarTransporte(transporte)
  const negocio = () => llamadas.filter((llamada) => !esCsrf(llamada))
  return { llamadas, negocio, csrfSolicitados: () => llamadas.filter(esCsrf).length }
}

beforeEach(() => {
  onSesionExpirada(null)
})

afterEach(() => {
  vi.unstubAllEnvs()
  vi.unstubAllGlobals()
  usarTransporte(transporteWeb)
})

describe('transporte web', () => {
  it('conserva fetch con cookies del navegador (credentials: include) y la misma forma de solicitud', async () => {
    const fetchSimulado = vi.fn(async () => new Response(JSON.stringify({ token: 'abc' }), { status: 200 }))
    vi.stubGlobal('fetch', fetchSimulado)

    await transporteWeb.enviar('/api/auth/csrf', { method: 'GET', headers: {} })
    await transporteWeb.enviar('/api/me/transacciones', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{"monto":125.5}' })

    expect(fetchSimulado).toHaveBeenNthCalledWith(1, '/api/auth/csrf', { method: 'GET', headers: {}, body: undefined, credentials: 'include' })
    expect(fetchSimulado).toHaveBeenNthCalledWith(2, '/api/me/transacciones', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: '{"monto":125.5}',
      credentials: 'include',
    })
  })

  it('el cliente usa fetch mientras nadie sustituya el transporte', async () => {
    const fetchSimulado = vi.fn(async () => new Response(JSON.stringify({ id: 1 }), { status: 200, headers: { 'Content-Type': 'application/json' } }))
    vi.stubGlobal('fetch', fetchSimulado)

    await expect(http.get('/me/usuario-financiero')).resolves.toEqual({ id: 1 })
    expect(fetchSimulado).toHaveBeenCalledWith('/api/me/usuario-financiero', expect.objectContaining({ method: 'GET', credentials: 'include' }))
  })
})

describe('http', () => {
  it('GET envía la consulta sin cabeceras ni token anti-CSRF y devuelve el JSON', async () => {
    const { llamadas } = instalarTransporte(() => respuesta(200, { total: 3 }))

    await expect(http.get('/me/transacciones', { pagina: 2, concepto: 'Café y pan', vacio: '', nulo: null })).resolves.toEqual({ total: 3 })

    expect(llamadas).toEqual([{ url: '/api/me/transacciones?pagina=2&concepto=Caf%C3%A9+y+pan', method: 'GET', headers: {}, body: undefined }])
  })

  it('una respuesta 204 devuelve undefined sin leer el cuerpo', async () => {
    const vacia = respuesta(204)
    instalarTransporte(() => vacia)

    await expect(http.patch('/me/transacciones/7/anular')).resolves.toBeUndefined()
    expect(vacia.json).not.toHaveBeenCalled()
  })

  it('las escrituras piden el token anti-CSRF una sola vez y lo envían con el cuerpo JSON', async () => {
    const { negocio, csrfSolicitados } = instalarTransporte(() => respuesta(201, { id: 10 }))

    await http.post('/me/transacciones', { monto: 125.5, tipo: 'Egreso' })
    await http.put('/me/transacciones/10', { monto: 130 })

    expect(csrfSolicitados()).toBe(1)
    expect(negocio()).toEqual([
      { url: '/api/me/transacciones', method: 'POST', headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': 'token-1' }, body: '{"monto":125.5,"tipo":"Egreso"}' },
      { url: '/api/me/transacciones/10', method: 'PUT', headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': 'token-1' }, body: '{"monto":130}' },
    ])
  })

  it('las escrituras simultáneas comparten una sola solicitud del token', async () => {
    const { csrfSolicitados } = instalarTransporte(() => respuesta(204))

    await Promise.all([http.delete('/me/cortes/1'), http.patch('/me/transacciones/2/anular'), http.post('/auth/logout')])

    expect(csrfSolicitados()).toBe(1)
  })

  it('POST sin cuerpo envía un objeto vacío', async () => {
    const { negocio } = instalarTransporte(() => respuesta(204))

    await http.post('/auth/logout')

    expect(negocio()[0]).toMatchObject({ body: '{}', headers: { 'Content-Type': 'application/json' } })
  })

  it('reintenta una sola vez con un token nuevo tras 400 auth.csrf_invalido', async () => {
    let intentos = 0
    const { negocio, csrfSolicitados } = instalarTransporte(() =>
      ++intentos === 1 ? respuesta(400, { code: 'auth.csrf_invalido', title: 'Token inválido' }) : respuesta(200, { id: 5 }),
    )

    await expect(http.post('/me/transacciones', { monto: 1 })).resolves.toEqual({ id: 5 })

    expect(csrfSolicitados()).toBe(2)
    expect(negocio().map((llamada) => llamada.headers['X-XSRF-TOKEN'])).toEqual(['token-1', 'token-2'])
  })

  it('no reintenta más de una vez si el token sigue siendo rechazado', async () => {
    const { negocio } = instalarTransporte(() => respuesta(400, { code: 'auth.csrf_invalido', detail: 'La solicitud no es válida.' }))

    const error = await http.post('/me/transacciones', { monto: 1 }).catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 400, code: 'auth.csrf_invalido', message: 'La solicitud no es válida.' })
    expect(negocio()).toHaveLength(2)
  })

  it('las lecturas no reintentan ante auth.csrf_invalido', async () => {
    const { negocio } = instalarTransporte(() => respuesta(400, { code: 'auth.csrf_invalido' }))

    await expect(http.get('/me/transacciones')).rejects.toBeInstanceOf(ApiError)
    expect(negocio()).toHaveLength(1)
  })

  it('descarta el token anti-CSRF al iniciar y al cerrar sesión', async () => {
    const { negocio } = instalarTransporte(() => respuesta(200, {}))

    await http.post('/me/usuario-financiero', { usuarioId: 1 })
    await http.post('/auth/login', { userNameOrEmail: 'ana', password: 'x' })
    await http.post('/me/usuario-financiero', { usuarioId: 2 })
    await http.post('/auth/logout')
    await http.post('/auth/login', { userNameOrEmail: 'ana', password: 'x' })

    expect(negocio().map((llamada) => llamada.headers['X-XSRF-TOKEN'])).toEqual(['token-1', 'token-1', 'token-2', 'token-2', 'token-3'])
  })

  it('no reutiliza un token que no se pudo obtener', async () => {
    let fallos = 0
    const llamadas: string[] = []
    usarTransporte({
      enviar: async (url) => {
        llamadas.push(url)
        if (url === '/api/auth/csrf') return ++fallos === 1 ? respuesta(503) : csrf('token-ok')
        return respuesta(204)
      },
    })

    await expect(http.post('/me/cortes', { anio: 2026, mes: 12 })).rejects.toMatchObject({ status: 503, message: 'No se pudo preparar la solicitud segura.' })
    await expect(http.post('/me/cortes', { anio: 2026, mes: 12 })).resolves.toBeUndefined()
    expect(llamadas).toEqual(['/api/auth/csrf', '/api/auth/csrf', '/api/me/cortes'])
  })
})

describe('errores', () => {
  it('convierte ProblemDetails en ApiError con el detalle como mensaje', async () => {
    instalarTransporte(() => respuesta(409, { title: 'Conflicto', detail: 'El período ya está cerrado.', code: 'cortes.periodo_cerrado' }))

    await expect(http.post('/me/transacciones', {})).rejects.toMatchObject({
      name: 'ApiError',
      status: 409,
      code: 'cortes.periodo_cerrado',
      message: 'El período ya está cerrado.',
    })
  })

  it('usa el primer error de validación cuando no hay detalle', async () => {
    instalarTransporte(() => respuesta(400, { title: 'Validación', errors: { Monto: ['El monto debe ser mayor que cero.'], Fecha: ['Fecha inválida.'] } }))

    const error = (await http.post('/me/transacciones', {}).catch((e: unknown) => e)) as ApiError

    expect(error.message).toBe('El monto debe ser mayor que cero.')
    expect(error.fieldErrors).toEqual({ Monto: ['El monto debe ser mayor que cero.'], Fecha: ['Fecha inválida.'] })
  })

  it('usa el mensaje por estado y, si el cuerpo no es JSON, el texto de estado', async () => {
    let estado = 404
    instalarTransporte(() => respuesta(estado, estado === 404 ? { title: 'Not Found' } : undefined, 'Bad Gateway'))

    await expect(http.get('/me/transacciones/99')).rejects.toMatchObject({ status: 404, message: 'El recurso solicitado no existe.' })
    estado = 502
    await expect(http.get('/me/transacciones/99')).rejects.toMatchObject({ status: 502, message: 'Bad Gateway', problem: { title: 'Bad Gateway' } })
  })

  it('un 401 fuera de /auth avisa que la sesión expiró; en /auth no', async () => {
    const alExpirar = vi.fn()
    onSesionExpirada(alExpirar)
    instalarTransporte(() => respuesta(401, { title: 'Unauthorized' }))

    await expect(http.get('/auth/me')).rejects.toMatchObject({ status: 401 })
    expect(alExpirar).not.toHaveBeenCalled()

    await expect(http.get('/me/transacciones')).rejects.toMatchObject({ status: 401, message: 'Su sesión expiró o no ha iniciado sesión.' })
    expect(alExpirar).toHaveBeenCalledTimes(1)
  })

  it('un fallo de red se convierte en ApiError con estado 0', async () => {
    instalarTransporte(() => Promise.reject(new TypeError('Failed to fetch')))

    await expect(http.get('/me/transacciones')).rejects.toMatchObject({
      name: 'ApiError',
      status: 0,
      message: 'No se pudo conectar con el servidor. Verifique que la API esté en ejecución.',
    })
  })
})

describe('cierre de sesión con un transporte propio', () => {
  it('retira la sesión del transporte tras cerrar sesión, tanto si la API responde como si falla la red', async () => {
    const olvidarSesion = vi.fn(async () => undefined)
    let conRed = true
    instalarTransporte(() => (conRed ? respuesta(204) : Promise.reject(new TypeError('offline'))), olvidarSesion)

    await http.post('/auth/logout')
    expect(olvidarSesion).toHaveBeenCalledTimes(1)

    conRed = false
    await expect(http.post('/auth/logout')).rejects.toMatchObject({ status: 0 })
    expect(olvidarSesion).toHaveBeenCalledTimes(2)
  })

  it('también la retira si no se pudo obtener el token anti-CSRF, y conserva el error original', async () => {
    const olvidarSesion = vi.fn(async () => {
      throw new Error('no debería ocultar el error del cierre')
    })
    usarTransporte({ enviar: () => Promise.reject(new TypeError('offline')), olvidarSesion })

    await expect(http.post('/auth/logout')).rejects.toMatchObject({ status: 0 })
    expect(olvidarSesion).toHaveBeenCalledTimes(1)
  })

  it('no toca la sesión del transporte en otras solicitudes, ni la web define cómo hacerlo', async () => {
    const olvidarSesion = vi.fn(async () => undefined)
    instalarTransporte(() => respuesta(200, {}), olvidarSesion)

    await http.post('/auth/login', {})
    await http.get('/auth/me')

    expect(olvidarSesion).not.toHaveBeenCalled()
    expect(transporteWeb.olvidarSesion).toBeUndefined()
  })
})

describe('mensajes de red en la app instalada', () => {
  beforeEach(() => {
    vi.stubEnv('MODE', 'mobile')
  })

  it('una escritura enviada sin respuesta queda pendiente de confirmar', async () => {
    instalarTransporte(() => Promise.reject(new TypeError('The network connection was lost.')))

    await expect(http.post('/me/transacciones', { monto: 125.5 })).rejects.toMatchObject({
      status: 0,
      message: 'No se pudo confirmar si la operación se guardó. Revise el historial antes de repetirla.',
    })
  })

  it('si la escritura no llegó a enviarse (sin token anti-CSRF) se informa la falta de conexión', async () => {
    usarTransporte({ enviar: () => Promise.reject(new TypeError('offline')) })

    await expect(http.post('/me/transacciones', { monto: 125.5 })).rejects.toMatchObject({
      status: 0,
      message: 'No se pudo conectar con el servidor. Revise su conexión a internet e intente de nuevo.',
    })
  })

  it('las lecturas y el inicio de sesión informan la falta de conexión', async () => {
    instalarTransporte(() => Promise.reject(new TypeError('offline')))
    const sinConexion = 'No se pudo conectar con el servidor. Revise su conexión a internet e intente de nuevo.'

    await expect(http.get('/me/transacciones')).rejects.toMatchObject({ message: sinConexion })
    await expect(http.post('/auth/login', {})).rejects.toMatchObject({ message: sinConexion })
  })

  it('el cierre de sesión sin red avisa que solo se cerró en el dispositivo', async () => {
    instalarTransporte(
      () => Promise.reject(new TypeError('offline')),
      async () => undefined,
    )

    await expect(http.post('/auth/logout')).rejects.toMatchObject({
      message: 'Se cerró la sesión en este dispositivo, pero no se pudo confirmar el cierre en el servidor.',
    })
  })
})
