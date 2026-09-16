import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, EyeOff, WandSparkles } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { Button } from '@/shared/ui/Button'
import { Field, Input } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import { useResetearPassword } from '../api/users.api'
import { generarPasswordTemporal } from '../password'
import type { Cuenta } from '../types/users.types'
import { esquemaPassword } from './UserForm'

const esquema = z
  .object({ newPassword: esquemaPassword, confirmacion: z.string() })
  .refine((v) => v.newPassword === v.confirmacion, { path: ['confirmacion'], message: 'Las contraseñas no coinciden.' })
type Formulario = z.infer<typeof esquema>

export function ResetPasswordDialog({ cuenta, onClose }: { cuenta: Cuenta; onClose: () => void }) {
  const resetear = useResetearPassword()
  const [verPassword, setVerPassword] = useState(false)
  const {
    register,
    handleSubmit,
    setError,
    setValue,
    formState: { errors },
  } = useForm<Formulario>({ resolver: zodResolver(esquema), defaultValues: { newPassword: '', confirmacion: '' } })

  const onSubmit = handleSubmit((valores) =>
    resetear.mutate(
      { id: cuenta.id, newPassword: valores.newPassword },
      {
        onSuccess: () => {
          toast.success('Contraseña restablecida. La cuenta se desbloqueó y sus sesiones abiertas se cerraron.')
          onClose()
        },
        onError: (error) => manejarErrorDeFormulario(error, setError, ['newPassword']),
      },
    ),
  )

  return (
    <Modal
      open
      onClose={onClose}
      title="Restablecer contraseña"
      description={`Defina una contraseña temporal para @${cuenta.userName}.`}
      size="sm"
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="reset-password-form" loading={resetear.isPending}>
            Restablecer
          </Button>
        </>
      }
    >
      <form id="reset-password-form" onSubmit={onSubmit} noValidate className="grid gap-4">
        <Field label="Nueva contraseña" required error={errors.newPassword?.message} hint="Compártala por un canal seguro. No se volverá a mostrar.">
          {(props) => (
            <div className="relative">
              <Input {...props} {...register('newPassword')} type={verPassword ? 'text' : 'password'} autoComplete="new-password" className="pr-10" autoFocus />
              <button
                type="button"
                onClick={() => setVerPassword((valor) => !valor)}
                aria-label={verPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
                className="absolute inset-y-0 right-0 flex w-10 cursor-pointer items-center justify-center text-fg-subtle hover:text-fg"
              >
                {verPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
              </button>
            </div>
          )}
        </Field>
        <Field label="Confirmar contraseña" required error={errors.confirmacion?.message}>
          {(props) => <Input {...props} {...register('confirmacion')} type={verPassword ? 'text' : 'password'} autoComplete="new-password" />}
        </Field>
        <Button
          variant="ghost"
          size="sm"
          icon={<WandSparkles className="size-4" />}
          className="justify-self-start"
          onClick={() => {
            const password = generarPasswordTemporal()
            setValue('newPassword', password, { shouldValidate: true })
            setValue('confirmacion', password, { shouldValidate: true })
            setVerPassword(true)
          }}
        >
          Generar contraseña segura
        </Button>
      </form>
    </Modal>
  )
}
