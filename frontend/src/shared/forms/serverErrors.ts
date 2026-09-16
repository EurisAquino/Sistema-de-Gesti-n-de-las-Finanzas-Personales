import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { toast } from 'sonner'
import { ApiError, mensajeDeError } from '@/shared/api/httpClient'

/**
 * Muestra los errores de la API: los de validación se asocian a su campo del formulario
 * y el resto (conflictos, reglas de negocio) se notifican con un toast.
 */
export function manejarErrorDeFormulario<T extends FieldValues>(error: unknown, setError: UseFormSetError<T>, campos: readonly Path<T>[]) {
  if (error instanceof ApiError && error.status === 400) {
    let asignados = 0
    for (const [campo, mensajes] of Object.entries(error.fieldErrors)) {
      if ((campos as readonly string[]).includes(campo)) {
        setError(campo as Path<T>, { type: 'server', message: mensajes[0] })
        asignados++
      }
    }
    if (asignados > 0) return
  }

  toast.error(mensajeDeError(error))
}
