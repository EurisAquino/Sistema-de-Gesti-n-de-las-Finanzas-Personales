import { CapacitorCookies, CapacitorHttp, type HttpResponse } from '@capacitor/core'
import type { RespuestaTransporte, Transporte } from './transporte'

/** Sin actividad de red durante este tiempo la solicitud se da por fallida, en lugar de esperar indefinidamente. */
const TIEMPO_MAXIMO_MS = 30_000

/**
 * Transporte de la app instalada (solo se carga en la compilación móvil). CapacitorHttp envía cada solicitud desde la
 * capa nativa (URLSession en iOS), cuyo almacén de cookies guarda y reenvía las cookies HttpOnly de la API (sesión y
 * antifalsificación). Así la sesión no depende de las restricciones de cookies entre sitios del WebView.
 *
 * - Solo habla con el origen de la API configurada; cualquier otro destino se trata como un fallo de conexión.
 * - No sigue redirecciones: una respuesta 3xx llega como error y las cabeceras no viajan a otro host.
 * - Nunca entrega cabeceras al cliente (ver la nota de seguridad de FIO-03 en docs/movil.md).
 */
export function crearTransporteNativo(urlApi: string): Transporte {
  const origenApi = new URL(urlApi).origin
  const enCurso = new Set<Promise<HttpResponse>>()
  /** Cambia con cada inicio y cierre de sesión: permite saber si una limpieza diferida sigue siendo pertinente. */
  let versionSesion = 0

  return {
    async enviar(url, { method, headers, body }) {
      const destino = new URL(url)
      if (destino.origin !== origenApi) throw new TypeError('Destino no permitido para el transporte nativo.')

      const peticion = CapacitorHttp.request({
        url,
        method,
        headers,
        data: body,
        responseType: 'text',
        connectTimeout: TIEMPO_MAXIMO_MS,
        readTimeout: TIEMPO_MAXIMO_MS,
        disableRedirects: true,
      })
      enCurso.add(peticion)
      try {
        const respuesta = await peticion
        if (esExitosa(respuesta.status) && destino.pathname.endsWith('/auth/login')) versionSesion++
        return normalizarRespuesta(respuesta)
      } finally {
        enCurso.delete(peticion)
      }
    },

    async olvidarSesion() {
      const versionCerrada = ++versionSesion
      const pendientes = [...enCurso]
      // La app solo guarda cookies de la API: se eliminan todas, incluidas las copias que Capacitor sincroniza con el WebView.
      await CapacitorCookies.clearAllCookies()
      // Una solicitud enviada antes del cierre puede traer una cookie renovada: al terminar se limpia otra vez, salvo que ya haya otra sesión.
      if (pendientes.length > 0) {
        void Promise.allSettled(pendientes)
          .then(() => (versionSesion === versionCerrada ? CapacitorCookies.clearAllCookies() : undefined))
          .catch(() => undefined)
      }
    },
  }
}

const esExitosa = (status: number) => status >= 200 && status < 300

/**
 * Adapta la respuesta nativa al contrato del cliente. iOS ya interpreta los cuerpos `application/json`; el resto
 * (incluido `application/problem+json`) llega como texto. Igual que `Response.json()`, un cuerpo que no es JSON
 * produce un error de sintaxis.
 */
export function normalizarRespuesta({ status, data, headers }: Pick<HttpResponse, 'status' | 'data' | 'headers'>): RespuestaTransporte {
  const interpretadoPorElSistema = tipoDeContenido(headers).includes('application/json')
  return {
    ok: esExitosa(status),
    status,
    statusText: `El servidor respondió con el estado ${status}.`,
    json: async () => (interpretadoPorElSistema || typeof data !== 'string' ? (data as unknown) : (JSON.parse(data) as unknown)),
  }
}

function tipoDeContenido(headers: HttpResponse['headers'] | undefined): string {
  const clave = Object.keys(headers ?? {}).find((nombre) => nombre.toLowerCase() === 'content-type')
  return clave ? String(headers?.[clave]).toLowerCase() : ''
}
