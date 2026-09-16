import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, EyeOff, LogIn } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { ApiError, mensajeDeError } from '@/shared/api/httpClient'
import { Button } from '@/shared/ui/Button'
import { Alert } from '@/shared/ui/Feedback'
import { Field, Input } from '@/shared/ui/Form'
import { useAuth } from '../hooks/useAuth'

const esquema = z.object({
  userNameOrEmail: z.string().trim().min(1, 'Ingrese su usuario o correo electrónico.').max(256, 'Máximo 256 caracteres.'),
  password: z.string().min(1, 'Ingrese su contraseña.').max(128, 'Máximo 128 caracteres.'),
})
type Formulario = z.infer<typeof esquema>

export function LoginForm() {
  const { login } = useAuth()
  const [error, setError] = useState<string | null>(null)
  const [verPassword, setVerPassword] = useState(false)
  const {
    register,
    handleSubmit,
    resetField,
    setError: setErrorDeCampo,
    formState: { errors, isSubmitting },
  } = useForm<Formulario>({ resolver: zodResolver(esquema), defaultValues: { userNameOrEmail: '', password: '' } })

  const onSubmit = handleSubmit(async (valores) => {
    setError(null)
    try {
      // Al guardarse la sesión, LoginPage redirige a la ruta que corresponda.
      await login(valores)
    } catch (e) {
      resetField('password')
      const erroresDeCampo = e instanceof ApiError && e.status === 400 ? Object.entries(e.fieldErrors) : []
      if (erroresDeCampo.length > 0) {
        for (const [campo, mensajes] of erroresDeCampo) {
          if (campo === 'userNameOrEmail' || campo === 'password') setErrorDeCampo(campo, { type: 'server', message: mensajes[0] })
        }
      } else {
        setError(mensajeDeError(e))
      }
    }
  })

  return (
    <form onSubmit={onSubmit} noValidate className="space-y-4">
      {error && <Alert tone="danger">{error}</Alert>}

      <Field label="Usuario o correo electrónico" required error={errors.userNameOrEmail?.message}>
        {(props) => <Input {...props} {...register('userNameOrEmail')} autoComplete="username" autoFocus />}
      </Field>

      <Field label="Contraseña" required error={errors.password?.message}>
        {(props) => (
          <div className="relative">
            <Input {...props} {...register('password')} type={verPassword ? 'text' : 'password'} autoComplete="current-password" className="pr-10" />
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

      <Button type="submit" loading={isSubmitting} icon={<LogIn className="size-4" />} className="w-full">
        Iniciar sesión
      </Button>
    </form>
  )
}
