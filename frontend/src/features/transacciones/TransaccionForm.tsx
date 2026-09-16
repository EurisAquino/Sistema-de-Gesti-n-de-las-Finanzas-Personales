import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { ArrowDownLeft, ArrowUpRight, CreditCard } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import { useCatalogo, visiblePara, type AutoriaCatalogo } from '@/features/catalogos/api'
import { useEgresos } from '@/features/egresos/api'
import { useIngresos } from '@/features/ingresos/api'
import { misFinanzasKeys, obtenerMiLimiteEgresos, useRegistrarMiTransaccion } from '@/features/mis-finanzas/api/misFinanzas.api'
import type { Usuario } from '@/features/usuarios/api'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { http } from '@/shared/api/httpClient'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { formatMoneda, hoyIso } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Alert } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Select, Textarea } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import { transaccionKeys, useRegistrarTransaccion, type EstadoLimiteEgresos, type TipoTransaccion, type TransaccionRegistrada } from './api'
import { describirLimite, proyectarLimite, tarjetaValida } from './reglas'

const idRequerido = (mensaje: string) => z.number({ error: mensaje }).int().positive(mensaje)

const esquema = z.object({
  tipo: z.enum(['Egreso', 'Ingreso']),
  usuarioId: idRequerido('Seleccione el usuario.'),
  conceptoId: idRequerido('Seleccione el concepto.'),
  tipoPagoId: idRequerido('Seleccione el tipo de pago.'),
  fechaTransaccion: z
    .string()
    .min(1, 'La fecha es obligatoria.')
    .refine((fecha) => fecha <= hoyIso(), 'La fecha no puede ser futura.'),
  monto: z
    .number({ error: 'Ingrese el monto.' })
    .positive('El monto debe ser mayor que cero.')
    .refine((monto) => /^\d+(\.\d{1,2})?$/.test(String(monto)), 'Máximo 2 decimales.'),
  numeroTarjeta: z
    .string()
    .trim()
    .refine((numero) => numero === '' || tarjetaValida(numero), 'El número de tarjeta no es válido.'),
  comentario: z.string().trim().max(500, 'Máximo 500 caracteres.'),
})
type Formulario = z.infer<typeof esquema>

const CAMPOS = ['tipo', 'usuarioId', 'conceptoId', 'tipoPagoId', 'fechaTransaccion', 'monto', 'numeroTarjeta', 'comentario'] as const

interface TransaccionFormProps {
  onClose: () => void
  tipoInicial?: TipoTransaccion
  /**
   * Registro propio: la transacción se asigna al usuario financiero de la sesión (la API lo resuelve y no acepta usuarioId).
   * Sin este valor, un administrador elige el usuario.
   */
  usuarioPropio?: Usuario
}

export function TransaccionForm({ onClose, tipoInicial = 'Egreso', usuarioPropio }: TransaccionFormProps) {
  const { usuario, usuarios } = useUsuarioActivo()
  const egresos = useEgresos()
  const ingresos = useIngresos()
  const tiposPago = useCatalogo('tipos-pago')
  const registrarComoAdmin = useRegistrarTransaccion()
  const registrarPropia = useRegistrarMiTransaccion()
  const esPropia = Boolean(usuarioPropio)

  const {
    register,
    handleSubmit,
    watch,
    setValue,
    resetField,
    setError,
    formState: { errors },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: { tipo: tipoInicial, usuarioId: usuarioPropio?.id ?? usuario?.id, fechaTransaccion: hoyIso(), numeroTarjeta: '', comentario: '' },
  })

  const [tipo, usuarioId, tipoPagoId, fecha, monto] = watch(['tipo', 'usuarioId', 'tipoPagoId', 'fechaTransaccion', 'monto'])
  const esEgreso = tipo === 'Egreso'
  // Un administrador que registra para un usuario solo puede usar catálogos globales o personales de ese usuario.
  // En el registro propio la API ya devuelve únicamente los catálogos visibles para el usuario de la sesión.
  const disponible = (item: { autoria: AutoriaCatalogo }) => esPropia || visiblePara(usuarioId)(item)
  const conceptos = esEgreso ? egresos.data?.filter((e) => e.activo && disponible(e)) : ingresos.data?.filter((i) => i.activo && disponible(i))
  const tipoPagoSeleccionado = tiposPago.data?.find((t) => t.id === tipoPagoId)
  const usaTarjeta = tipoPagoSeleccionado?.descripcion.toLowerCase().includes('tarjeta') ?? false

  const limite = useQuery({
    queryKey: esPropia ? misFinanzasKeys.limite(fecha) : transaccionKeys.limite(usuarioId, fecha),
    queryFn: () =>
      esPropia ? obtenerMiLimiteEgresos(fecha) : http.get<EstadoLimiteEgresos>('/transacciones/limite-egresos', { usuarioId, fecha }),
    enabled: esEgreso && usuarioId > 0 && Boolean(fecha),
  })
  const proyeccion = limite.data ? proyectarLimite(limite.data, monto) : undefined
  const avisoLimite = proyeccion && (proyeccion.nivel === 'Alerta' || proyeccion.nivel === 'Excedido') ? describirLimite(proyeccion) : undefined

  const cambiarTipo = (nuevo: TipoTransaccion) => {
    setValue('tipo', nuevo)
    resetField('conceptoId')
  }

  const alRegistrar = ({ transaccion, estadoLimite }: TransaccionRegistrada) => {
    toast.success(`Transacción No. ${transaccion.id} registrada por ${formatMoneda(transaccion.monto)}.`)
    if (estadoLimite && (estadoLimite.nivel === 'Excedido' || estadoLimite.nivel === 'Alerta')) {
      const { titulo, mensaje } = describirLimite(estadoLimite)
      toast.warning(titulo, { description: mensaje, duration: 8000 })
    }
    onClose()
  }

  const onSubmit = handleSubmit((valores) => {
    const opciones = { onSuccess: alRegistrar, onError: (error: unknown) => manejarErrorDeFormulario(error, setError, CAMPOS) }
    const datos = {
      tipo: valores.tipo,
      conceptoId: valores.conceptoId,
      tipoPagoId: valores.tipoPagoId,
      fechaTransaccion: valores.fechaTransaccion,
      monto: valores.monto,
      numeroTarjeta: usaTarjeta && valores.numeroTarjeta ? valores.numeroTarjeta : null,
      comentario: valores.comentario || null,
    }

    if (esPropia) {
      registrarPropia.mutate(datos, opciones)
    } else {
      registrarComoAdmin.mutate({ ...datos, usuarioId: valores.usuarioId }, opciones)
    }
  })

  return (
    <Modal
      open
      onClose={onClose}
      title="Registrar transacción"
      description="Los datos de tarjeta se guardan enmascarados (solo últimos 4 dígitos)."
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="transaccion-form" loading={registrarComoAdmin.isPending || registrarPropia.isPending}>
            Registrar {esEgreso ? 'egreso' : 'ingreso'}
          </Button>
        </>
      }
    >
      <form id="transaccion-form" onSubmit={onSubmit} noValidate className="grid gap-4 sm:grid-cols-2">
        <SegmentedControl<TipoTransaccion>
          label="Tipo de transacción"
          value={tipo}
          onChange={cambiarTipo}
          className="sm:col-span-2"
          options={[
            { value: 'Egreso', label: 'Egreso', icon: <ArrowUpRight className="size-4" />, activeClassName: 'text-expense' },
            { value: 'Ingreso', label: 'Ingreso', icon: <ArrowDownLeft className="size-4" />, activeClassName: 'text-income' },
          ]}
        />

        {usuarioPropio ? (
          <Field label="Usuario">{(props) => <Input {...props} value={usuarioPropio.nombre} disabled readOnly />}</Field>
        ) : (
          <Field label="Usuario" required error={errors.usuarioId?.message}>
            {(props) => (
              <Select {...props} {...register('usuarioId', { valueAsNumber: true })}>
                <option value="">Seleccione…</option>
                {usuarios.map((u) => (
                  <option key={u.id} value={u.id}>
                    {u.nombre}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        )}

        <Field label="Fecha de la transacción" required error={errors.fechaTransaccion?.message}>
          {(props) => <Input {...props} {...register('fechaTransaccion')} type="date" max={hoyIso()} />}
        </Field>

        <Field label={esEgreso ? 'Gasto' : 'Ingreso'} required error={errors.conceptoId?.message}>
          {(props) => (
            <Select
              {...props}
              {...register('conceptoId', {
                valueAsNumber: true,
                onChange: (event) => {
                  const egreso = esEgreso ? egresos.data?.find((e) => e.id === Number(event.target.value)) : undefined
                  if (egreso) setValue('tipoPagoId', egreso.tipoPagoDefectoId, { shouldValidate: true })
                },
              })}
            >
              <option value="">Seleccione…</option>
              {conceptos?.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.descripcion}
                </option>
              ))}
            </Select>
          )}
        </Field>

        <Field label="Tipo de pago" required error={errors.tipoPagoId?.message} hint={esEgreso ? 'Se propone el del gasto seleccionado.' : undefined}>
          {(props) => (
            <Select {...props} {...register('tipoPagoId', { valueAsNumber: true })}>
              <option value="">Seleccione…</option>
              {tiposPago.data
                ?.filter((t) => t.activo && disponible(t))
                .map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.descripcion}
                  </option>
                ))}
            </Select>
          )}
        </Field>

        <Field label="Monto (RD$)" required error={errors.monto?.message}>
          {(props) => <Input {...props} {...register('monto', { valueAsNumber: true })} type="number" min={0.01} step="0.01" placeholder="0.00" className="tabular" />}
        </Field>

        {usaTarjeta ? (
          <Field label="No. de tarjeta" error={errors.numeroTarjeta?.message} hint="Opcional.">
            {(props) => (
              <div className="relative">
                <CreditCard className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
                <Input {...props} {...register('numeroTarjeta')} inputMode="numeric" autoComplete="cc-number" placeholder="4111 1111 1111 1111" className="pl-9" />
              </div>
            )}
          </Field>
        ) : (
          <div className="hidden sm:block" />
        )}

        <Field label="Comentario" error={errors.comentario?.message} className="sm:col-span-2">
          {(props) => <Textarea {...props} {...register('comentario')} placeholder="Detalle opcional de la transacción" />}
        </Field>

        {avisoLimite && proyeccion && (
          <div className="sm:col-span-2">
            <Alert tone={avisoLimite.tono === 'danger' ? 'danger' : 'warning'} title={avisoLimite.titulo}>
              Con este egreso llegaría a {formatMoneda(proyeccion.totalEgresos)} de {formatMoneda(proyeccion.limite)} ({Math.round(proyeccion.porcentajeUtilizado)}%). Puede registrarlo de todas formas.
            </Alert>
          </div>
        )}
      </form>
    </Modal>
  )
}
