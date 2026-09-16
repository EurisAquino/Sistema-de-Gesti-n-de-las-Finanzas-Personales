import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, EyeOff, WandSparkles } from 'lucide-react'
import { useForm, type FieldValues, type Path, type UseFormSetError } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import type { Rol } from '@/features/auth/types/auth.types'
import { ApiError } from '@/shared/api/httpClient'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { Button } from '@/shared/ui/Button'
import { Field, Input, SegmentedControl } from '@/shared/ui/Form'
import { useCrearCuenta, useEditarPerfil } from '../api/users.api'
import { cumplePoliticaPassword, generarPasswordTemporal } from '../password'
import type { Cuenta } from '../types/users.types'

export const esquemaPerfil = z.object({
  firstName: z.string().trim().min(1, 'El nombre es obligatorio.').max(100, 'Máximo 100 caracteres.'),
  lastName: z.string().trim().min(1, 'El apellido es obligatorio.').max(100, 'Máximo 100 caracteres.'),
  phone: z
    .string()
    .trim()
    .max(30, 'Máximo 30 caracteres.')
    .regex(/^[0-9+()\-\s]*$/, 'Solo dígitos, espacios y los símbolos + ( ) -.'),
})

export const esquemaCredenciales = z.object({
  email: z
    .string()
    .trim()
    .min(1, 'El correo electrónico es obligatorio.')
    .max(256, 'Máximo 256 caracteres.')
    .regex(/^[^@\s]+@[^@\s]+\.[^@\s]+$/, 'El correo electrónico no tiene un formato válido.'),
  userName: z
    .string()
    .trim()
    .min(3, 'Entre 3 y 50 caracteres.')
    .max(50, 'Entre 3 y 50 caracteres.')
    .regex(/^[a-zA-Z0-9._-]+$/, 'Solo letras, números, punto, guion y guion bajo.'),
})

export const esquemaPassword = z
  .string()
  .min(8, 'Mínimo 8 caracteres.')
  .max(128, 'Máximo 128 caracteres.')
  .refine(cumplePoliticaPassword, 'Debe incluir mayúscula, minúscula, número y símbolo.')

const esquemaCrear = esquemaPerfil.extend(esquemaCredenciales.shape).extend({
  password: esquemaPassword,
  role: z.enum(['Admin', 'User']),
})

type FormularioCrear = z.infer<typeof esquemaCrear>
type FormularioPerfil = z.infer<typeof esquemaPerfil>

/** Asocia los conflictos de email/usuario (409) a su campo; el resto se maneja como cualquier error de formulario. */
export function manejarErrorDeCuenta<T extends FieldValues & { email?: string; userName?: string }>(
  error: unknown,
  setError: UseFormSetError<T>,
  campos: readonly Path<T>[],
) {
  if (error instanceof ApiError && error.code === 'identidad.email_duplicado' && campos.includes('email' as Path<T>)) {
    setError('email' as Path<T>, { type: 'server', message: error.message })
    return
  }
  if (error instanceof ApiError && error.code === 'identidad.username_duplicado' && campos.includes('userName' as Path<T>)) {
    setError('userName' as Path<T>, { type: 'server', message: error.message })
    return
  }
  if (error instanceof ApiError && error.code === 'identidad.password_invalida' && campos.includes('password' as Path<T>)) {
    setError('password' as Path<T>, { type: 'server', message: error.message })
    return
  }
  manejarErrorDeFormulario(error, setError, campos)
}

export function CrearCuentaForm({ onCreada, onCancelar }: { onCreada: (cuenta: Cuenta) => void; onCancelar: () => void }) {
  const crear = useCrearCuenta()
  const [verPassword, setVerPassword] = useState(false)
  const {
    register,
    handleSubmit,
    setError,
    setValue,
    watch,
    formState: { errors },
  } = useForm<FormularioCrear>({
    resolver: zodResolver(esquemaCrear),
    defaultValues: { firstName: '', lastName: '', phone: '', email: '', userName: '', password: '', role: 'User' },
  })
  const role = watch('role')

  const onSubmit = handleSubmit((valores) =>
    crear.mutate(
      { ...valores, phone: valores.phone || null },
      {
        onSuccess: (cuenta) => {
          toast.success(`Cuenta "${cuenta.userName}" creada.`)
          onCreada(cuenta)
        },
        onError: (error) => manejarErrorDeCuenta(error, setError, ['firstName', 'lastName', 'phone', 'email', 'userName', 'password', 'role']),
      },
    ),
  )

  return (
    <form onSubmit={onSubmit} noValidate className="grid gap-4 sm:grid-cols-2">
      <Field label="Nombre" required error={errors.firstName?.message}>
        {(props) => <Input {...props} {...register('firstName')} autoFocus />}
      </Field>
      <Field label="Apellido" required error={errors.lastName?.message}>
        {(props) => <Input {...props} {...register('lastName')} />}
      </Field>
      <Field label="Correo electrónico" required error={errors.email?.message}>
        {(props) => <Input {...props} {...register('email')} type="email" autoComplete="off" />}
      </Field>
      <Field label="Nombre de usuario" required error={errors.userName?.message}>
        {(props) => <Input {...props} {...register('userName')} autoComplete="off" />}
      </Field>
      <Field label="Teléfono" error={errors.phone?.message}>
        {(props) => <Input {...props} {...register('phone')} type="tel" />}
      </Field>
      <div className="flex flex-col gap-1.5">
        <span className="text-sm font-medium">Rol</span>
        <SegmentedControl<Rol>
          label="Rol"
          value={role}
          onChange={(valor) => setValue('role', valor)}
          options={[
            { value: 'User', label: 'Usuario' },
            { value: 'Admin', label: 'Administrador' },
          ]}
          className="w-full"
        />
      </div>

      <Field
        label="Contraseña temporal"
        required
        error={errors.password?.message}
        hint="Compártala por un canal seguro. No se volverá a mostrar."
        className="sm:col-span-2"
      >
        {(props) => (
          <div className="flex gap-2">
            <div className="relative flex-1">
              <Input {...props} {...register('password')} type={verPassword ? 'text' : 'password'} autoComplete="new-password" className="pr-10" />
              <button
                type="button"
                onClick={() => setVerPassword((valor) => !valor)}
                aria-label={verPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
                className="absolute inset-y-0 right-0 flex w-10 cursor-pointer items-center justify-center text-fg-subtle hover:text-fg"
              >
                {verPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
              </button>
            </div>
            <Button
              variant="secondary"
              icon={<WandSparkles className="size-4" />}
              onClick={() => {
                setValue('password', generarPasswordTemporal(), { shouldValidate: true })
                setVerPassword(true)
              }}
            >
              Generar
            </Button>
          </div>
        )}
      </Field>

      <div className="flex justify-end gap-2 sm:col-span-2">
        <Button variant="secondary" onClick={onCancelar}>
          Cancelar
        </Button>
        <Button type="submit" loading={crear.isPending}>
          Crear cuenta
        </Button>
      </div>
    </form>
  )
}

/** Edita solo los datos de perfil; credenciales, rol, estado y contraseña se gestionan por separado. */
export function PerfilCuentaForm({ cuenta, onGuardado }: { cuenta: Cuenta; onGuardado?: () => void }) {
  const editar = useEditarPerfil()
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isDirty },
  } = useForm<FormularioPerfil>({
    resolver: zodResolver(esquemaPerfil),
    defaultValues: { firstName: cuenta.firstName, lastName: cuenta.lastName, phone: cuenta.phone ?? '' },
  })

  const onSubmit = handleSubmit((valores) =>
    editar.mutate(
      { id: cuenta.id, datos: { firstName: valores.firstName, lastName: valores.lastName, phone: valores.phone || null } },
      {
        onSuccess: () => {
          toast.success('Perfil actualizado.')
          onGuardado?.()
        },
        onError: (error) => manejarErrorDeFormulario(error, setError, ['firstName', 'lastName', 'phone']),
      },
    ),
  )

  return (
    <form onSubmit={onSubmit} noValidate className="grid gap-4">
      <Field label="Nombre" required error={errors.firstName?.message}>
        {(props) => <Input {...props} {...register('firstName')} />}
      </Field>
      <Field label="Apellido" required error={errors.lastName?.message}>
        {(props) => <Input {...props} {...register('lastName')} />}
      </Field>
      <Field label="Teléfono" error={errors.phone?.message}>
        {(props) => <Input {...props} {...register('phone')} type="tel" />}
      </Field>
      <div className="flex justify-end">
        <Button type="submit" loading={editar.isPending} disabled={!isDirty}>
          Guardar perfil
        </Button>
      </div>
    </form>
  )
}
