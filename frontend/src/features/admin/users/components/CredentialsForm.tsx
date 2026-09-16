import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import type { z } from 'zod'
import { Button } from '@/shared/ui/Button'
import { Alert } from '@/shared/ui/Feedback'
import { Field, Input } from '@/shared/ui/Form'
import { useEditarCredenciales } from '../api/users.api'
import type { Cuenta } from '../types/users.types'
import { esquemaCredenciales, manejarErrorDeCuenta } from './UserForm'

type Formulario = z.infer<typeof esquemaCredenciales>

export function CredentialsForm({ cuenta }: { cuenta: Cuenta }) {
  const editar = useEditarCredenciales()
  const {
    register,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isDirty },
  } = useForm<Formulario>({
    resolver: zodResolver(esquemaCredenciales),
    defaultValues: { email: cuenta.email, userName: cuenta.userName },
  })

  const onSubmit = handleSubmit((valores) =>
    editar.mutate(
      { id: cuenta.id, datos: { email: valores.email, userName: valores.userName } },
      {
        onSuccess: (actualizada) => {
          toast.success('Credenciales actualizadas. Las sesiones abiertas de la cuenta se cerraron.')
          reset({ email: actualizada.email, userName: actualizada.userName })
        },
        onError: (error) => manejarErrorDeCuenta(error, setError, ['email', 'userName']),
      },
    ),
  )

  return (
    <form onSubmit={onSubmit} noValidate className="grid gap-4">
      <Alert tone="warning">Al cambiar el correo o el nombre de usuario se cierran las sesiones abiertas de la cuenta.</Alert>
      <Field label="Correo electrónico" required error={errors.email?.message}>
        {(props) => <Input {...props} {...register('email')} type="email" autoComplete="off" />}
      </Field>
      <Field label="Nombre de usuario" required error={errors.userName?.message}>
        {(props) => <Input {...props} {...register('userName')} autoComplete="off" />}
      </Field>
      <div className="flex justify-end">
        <Button type="submit" loading={editar.isPending} disabled={!isDirty}>
          Guardar credenciales
        </Button>
      </div>
    </form>
  )
}
