/**
 * Contrato mínimo entre el cliente HTTP (httpClient.ts) y el mecanismo que envía las solicitudes.
 * En la web es `fetch` del navegador, que gestiona las cookies HttpOnly de la sesión (credentials: 'include').
 * La app instalada usa el transporte nativo del dispositivo (transporteNativo.ts) con el mismo contrato.
 */
export interface SolicitudTransporte {
  method: string
  headers: Record<string, string>
  /** Cuerpo ya serializado como JSON. */
  body?: string
}

/** Lo único que el cliente lee de una respuesta. Las cabeceras (incluidas las cookies) nunca llegan a la aplicación. */
export interface RespuestaTransporte {
  readonly ok: boolean
  readonly status: number
  readonly statusText: string
  json(): Promise<unknown>
}

export interface Transporte {
  /** Resuelve con cualquier estado HTTP; rechaza solo si la solicitud no obtuvo respuesta (red, tiempo, destino no permitido). */
  enviar(url: string, solicitud: SolicitudTransporte): Promise<RespuestaTransporte>
  /** Retira la sesión del almacén de cookies del transporte al cerrar sesión. El navegador gestiona el suyo, así que la web no lo define. */
  olvidarSesion?(): Promise<void>
}

export const transporteWeb: Transporte = {
  enviar: (url, { method, headers, body }) => fetch(url, { method, headers, body, credentials: 'include' }),
}
