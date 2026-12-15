import { CapacitorCookies, CapacitorHttp, type HttpResponse } from '@capacitor/core'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { crearTransporteNativo, normalizarRespuesta } from './transporteNativo'

vi.mock('@capacitor/core', () => ({
  CapacitorHttp: { request: vi.fn() },
  CapacitorCookies: { clearAllCookies: vi.fn(async () => undefined) },
}))

const request = vi.mocked(CapacitorHttp.request)
const clearAllCookies = vi.mocked(CapacitorCookies.clearAllCookies)
const API = 'https://api.finora.test/api'

function nativa(status: number, data: unknown, contentType?: string): HttpResponse {
  return { status, data, headers: contentType ? { 'content-type': contentType } : {}, url: `${API}/x` }
}

/** Promesa que la prueba resuelve cuando quiere, para simular una respuesta que tarda. */
function diferida<T>() {
  let resolver!: (valor: T) => void
  const promesa = new Promise<T>((resolve) => (resolver = resolve))
  return { promesa, resolver }
}

beforeEach(() => {
  request.mockReset()
  clearAllCookies.mockClear()
})

describe('normalizarRespuesta', () => {
  it('devuelve tal cual el JSON que iOS ya interpretó', async () => {
    const respuesta = normalizarRespuesta(nativa(200, { token: 'abc' }, 'application/json; charset=utf-8'))

    expect(respuesta).toMatchObject({ ok: true, status: 200 })
    await expect(respuesta.json()).resolves.toEqual({ token: 'abc' })
  })

  it('interpreta ProblemDetails que llega como texto (application/problem+json)', async () => {
    const problema = { title: 'Validación', code: 'auth.csrf_invalido' }
    const respuesta = normalizarRespuesta(nativa(400, JSON.stringify(problema), 'application/problem+json'))

    expect(respuesta).toMatchObject({ ok: false, status: 400 })
    await expect(respuesta.json()).resolves.toEqual(problema)
  })

  it('reconoce la cabecera de tipo sin importar mayúsculas', async () => {
    const respuesta = normalizarRespuesta({ status: 200, data: 'texto', headers: { 'Content-Type': 'application/json' } })

    await expect(respuesta.json()).resolves.toBe('texto')
  })

  it('un cuerpo vacío o que no es JSON produce un error de sintaxis, como Response.json()', async () => {
    await expect(normalizarRespuesta(nativa(502, '', 'text/html')).json()).rejects.toBeInstanceOf(SyntaxError)
    await expect(normalizarRespuesta(nativa(502, '<html>Bad gateway</html>', 'text/html')).json()).rejects.toBeInstanceOf(SyntaxError)
  })

  it('solo los estados 2xx son correctos e incluye el estado en el texto', () => {
    expect(normalizarRespuesta(nativa(204, '')).ok).toBe(true)
    expect(normalizarRespuesta(nativa(302, '')).ok).toBe(false)
    expect(normalizarRespuesta(nativa(503, '')).statusText).toBe('El servidor respondió con el estado 503.')
  })
})

describe('crearTransporteNativo', () => {
  it('envía con la capa nativa, sin seguir redirecciones y con tiempo máximo', async () => {
    request.mockResolvedValue(nativa(201, { id: 1 }, 'application/json'))
    const transporte = crearTransporteNativo(API)

    const respuesta = await transporte.enviar(`${API}/me/transacciones`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': 't' },
      body: '{"monto":125.5}',
    })

    expect(request).toHaveBeenCalledWith({
      url: `${API}/me/transacciones`,
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': 't' },
      data: '{"monto":125.5}',
      responseType: 'text',
      connectTimeout: 30_000,
      readTimeout: 30_000,
      disableRedirects: true,
    })
    await expect(respuesta.json()).resolves.toEqual({ id: 1 })
  })

  it('no entrega cabeceras (como Set-Cookie) al cliente', async () => {
    request.mockResolvedValue({ ...nativa(200, { id: 1 }, 'application/json'), headers: { 'set-cookie': 'finanzas.auth=secreto; HttpOnly' } })

    const respuesta = await crearTransporteNativo(API).enviar(`${API}/auth/me`, { method: 'GET', headers: {} })

    expect(JSON.stringify(respuesta)).not.toContain('secreto')
    expect(Object.keys(respuesta).sort()).toEqual(['json', 'ok', 'status', 'statusText'])
  })

  it('rechaza cualquier destino fuera del origen de la API sin enviarlo', async () => {
    const transporte = crearTransporteNativo(API)

    await expect(transporte.enviar('https://otro.example/api/auth/me', { method: 'GET', headers: {} })).rejects.toBeInstanceOf(TypeError)
    await expect(transporte.enviar('http://api.finora.test/api/auth/me', { method: 'GET', headers: {} })).rejects.toBeInstanceOf(TypeError)
    await expect(transporte.enviar('/api/auth/me', { method: 'GET', headers: {} })).rejects.toBeInstanceOf(TypeError)
    expect(request).not.toHaveBeenCalled()
  })

  it('un fallo de red de la capa nativa rechaza la solicitud', async () => {
    request.mockRejectedValue(new Error('The Internet connection appears to be offline.'))

    await expect(crearTransporteNativo(API).enviar(`${API}/auth/me`, { method: 'GET', headers: {} })).rejects.toThrow('offline')
  })
})

describe('olvidarSesion', () => {
  it('elimina las cookies del dispositivo', async () => {
    await crearTransporteNativo(API).olvidarSesion?.()

    expect(clearAllCookies).toHaveBeenCalledTimes(1)
  })

  it('vuelve a limpiar cuando termina una solicitud enviada antes del cierre', async () => {
    const tardia = diferida<HttpResponse>()
    request.mockReturnValueOnce(tardia.promesa)
    const transporte = crearTransporteNativo(API)

    const lectura = transporte.enviar(`${API}/me/transacciones`, { method: 'GET', headers: {} })
    await transporte.olvidarSesion?.()
    expect(clearAllCookies).toHaveBeenCalledTimes(1)

    tardia.resolver(nativa(200, [], 'application/json'))
    await lectura
    await vi.waitFor(() => expect(clearAllCookies).toHaveBeenCalledTimes(2))
  })

  it('no borra una sesión nueva iniciada antes de que termine la solicitud tardía', async () => {
    const tardia = diferida<HttpResponse>()
    request.mockReturnValueOnce(tardia.promesa).mockResolvedValueOnce(nativa(200, { id: 'u1' }, 'application/json'))
    const transporte = crearTransporteNativo(API)

    const lectura = transporte.enviar(`${API}/me/transacciones`, { method: 'GET', headers: {} })
    await transporte.olvidarSesion?.()
    await transporte.enviar(`${API}/auth/login`, { method: 'POST', headers: {}, body: '{}' })

    tardia.resolver(nativa(200, [], 'application/json'))
    await lectura
    await new Promise((resolve) => setTimeout(resolve, 0))
    expect(clearAllCookies).toHaveBeenCalledTimes(1)
  })
})
