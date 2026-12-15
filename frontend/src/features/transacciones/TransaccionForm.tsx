import { useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { ArrowDownLeft, ArrowUpRight, CreditCard } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { z } from 'zod'
import { useCatalogo, visiblePara, type AutoriaCatalogo } from '@/features/catalogos/api'
import { useEgresos } from '@/features/egresos/api'
import { useIngresos } from '@/features/ingresos/api'
import { misFinanzasKeys, obtenerMiLimiteEgresos, useActualizarMiTransaccion, useRegistrarMiTransaccion } from '@/features/mis-finanzas/api/misFinanzas.api'
import type { Usuario } from '@/features/usuarios/api'
import { useUsuarioActivo } from '@/features/usuarios/UsuarioActivoContext'
import { http } from '@/shared/api/httpClient'
import { manejarErrorDeFormulario } from '@/shared/forms/serverErrors'
import { cn } from '@/shared/lib/cn'
import { formatMoneda, hoyIso } from '@/shared/lib/format'
import { Button } from '@/shared/ui/Button'
import { Alert } from '@/shared/ui/Feedback'
import { Field, Input, SegmentedControl, Select, Textarea } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import {
  transaccionKeys,
  useActualizarTransaccion,
  useRegistrarTransaccion,
  type EstadoLimiteEgresos,
  type TipoTransaccion,
  type Transaccion,
  type TransaccionRegistrada,
} from './api'
import { describirLimite, montoContadoEnLimite, proyectarLimite, tarjetaEnmascarada, tarjetaValida } from './reglas'

const idRequerido = (mensaje: string) => z.number({ error: mensaje }).int(mensaje).positive(mensaje)

/** La tarjeta ya registrada se muestra enmascarada; reenviarla sin cambios la conserva. */
const crearEsquema = (tarjetaRegistrada: string | null) =>
  z.object({
    tipo: z.enum(['Egreso', 'Ingreso'], { error: 'Indique si el movimiento es un Ingreso o un Egreso.' }),
    usuarioId: idRequerido('Seleccione el usuario al que pertenece el movimiento.'),
    conceptoId: idRequerido('Seleccione la categoría del movimiento en la lista.'),
    tipoPagoId: idRequerido('Seleccione el tipo de pago (por ejemplo, Efectivo).'),
    fechaTransaccion: z
      .string()
      .min(1, 'Indique la fecha en que ocurrió el movimiento.')
      .refine((fecha) => fecha <= hoyIso(), 'La fecha no puede ser posterior a hoy.'),
    monto: z
      .number({ error: 'Escriba el monto en números, por ejemplo 1500.50.' })
      .positive('El monto debe ser mayor que cero.')
      .refine((monto) => /^\d+(\.\d{1,2})?$/.test(String(monto)), 'El monto admite como máximo 2 decimales (centavos).'),
    numeroTarjeta: z
      .string()
      .trim()
      .refine(
        (numero) => numero === '' || tarjetaValida(numero) || (tarjetaEnmascarada(numero) && numero === tarjetaRegistrada),
        'El número de tarjeta no es válido: revise que tenga entre 13 y 19 dígitos y que esté bien escrito.',
      ),
    comentario: z.string().trim().max(500, 'El comentario admite como máximo 500 caracteres.'),
  })
type Formulario = z.infer<ReturnType<typeof crearEsquema>>

const CAMPOS = ['tipo', 'usuarioId', 'conceptoId', 'tipoPagoId', 'fechaTransaccion', 'monto', 'numeroTarjeta', 'comentario'] as const

const DEFINICIONES: { tipo: TipoTransaccion; texto: string; clase: string }[] = [
  { tipo: 'Egreso', texto: 'dinero que sale: compras, pagos de servicios, cuotas o cualquier gasto.', clase: 'text-expense' },
  { tipo: 'Ingreso', texto: 'dinero que recibe: salario, ventas, cobros o reembolsos.', clase: 'text-income' },
]

const EJEMPLOS_POR_DEFECTO: Record<TipoTransaccion, string> = {
  Egreso: 'Supermercado, Electricidad, Combustible',
  Ingreso: 'Salario, Ventas, Intereses',
}

interface TransaccionFormProps {
  onClose: () => void
  tipoInicial?: TipoTransaccion
  /**
   * Registro propio: la transacción se asigna al usuario financiero de la sesión (la API lo resuelve y no acepta usuarioId).
   * Sin este valor, un administrador elige el usuario.
   */
  usuarioPropio?: Usuario
  /** Transacción a editar. Sin este valor, el formulario registra una nueva. */
  transaccion?: Transaccion
}

export function TransaccionForm({ onClose, tipoInicial = 'Egreso', usuarioPropio, transaccion: original }: TransaccionFormProps) {
  const { usuario, usuarios } = useUsuarioActivo()
  const egresos = useEgresos()
  const ingresos = useIngresos()
  const tiposPago = useCatalogo('tipos-pago')
  const registrarComoAdmin = useRegistrarTransaccion()
  const registrarPropia = useRegistrarMiTransaccion()
  const editarComoAdmin = useActualizarTransaccion()
  const editarPropia = useActualizarMiTransaccion()
  const esPropia = Boolean(usuarioPropio)
  const editando = Boolean(original)
  const guardando = registrarComoAdmin.isPending || registrarPropia.isPending || editarComoAdmin.isPending || editarPropia.isPending
  const esquema = useMemo(() => crearEsquema(original?.numeroTarjeta ?? null), [original?.numeroTarjeta])

  const {
    register,
    handleSubmit,
    watch,
    setValue,
    setError,
    formState: { errors, submitCount },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: original
      ? {
          tipo: original.tipo,
          usuarioId: original.usuarioId,
          conceptoId: original.conceptoId,
          tipoPagoId: original.tipoPagoId,
          fechaTransaccion: original.fechaTransaccion,
          monto: original.monto,
          numeroTarjeta: original.numeroTarjeta ?? '',
          comentario: original.comentario ?? '',
        }
      : { tipo: tipoInicial, usuarioId: usuarioPropio?.id ?? usuario?.id, fechaTransaccion: hoyIso(), numeroTarjeta: '', comentario: '' },
  })

  const [tipo, usuarioId, tipoPagoId, fecha, monto] = watch(['tipo', 'usuarioId', 'tipoPagoId', 'fechaTransaccion', 'monto'])
  const esEgreso = tipo === 'Egreso'
  // Un administrador que registra para un usuario solo puede usar catálogos globales o personales de ese usuario.
  // En el registro propio la API ya devuelve únicamente los catálogos visibles para el usuario de la sesión.
  const disponible = (item: { autoria: AutoriaCatalogo }) => esPropia || visiblePara(usuarioId)(item)
  // Al editar se conserva el valor que ya tenía aunque se haya desactivado después (igual que la API).
  const conceptoOriginal = original?.tipo === tipo ? original.conceptoId : undefined
  const conceptos = (esEgreso ? egresos.data : ingresos.data)?.filter((c) => (c.activo && disponible(c)) || c.id === conceptoOriginal)
  const opcionesTipoPago = tiposPago.data?.filter((t) => (t.activo && disponible(t)) || t.id === original?.tipoPagoId)
  const tipoPagoSeleccionado = tiposPago.data?.find((t) => t.id === tipoPagoId)
  const usaTarjeta = tipoPagoSeleccionado?.descripcion.toLowerCase().includes('tarjeta') ?? false
  const ejemplos = conceptos?.filter((c) => c.activo).slice(0, 3).map((c) => c.descripcion).join(', ') || EJEMPLOS_POR_DEFECTO[tipo]

  const limite = useQuery({
    queryKey: esPropia ? misFinanzasKeys.limite(fecha) : transaccionKeys.limite(usuarioId, fecha),
    queryFn: () =>
      esPropia ? obtenerMiLimiteEgresos(fecha) : http.get<EstadoLimiteEgresos>('/transacciones/limite-egresos', { usuarioId, fecha }),
    enabled: esEgreso && usuarioId > 0 && Boolean(fecha),
  })
  const proyeccion = limite.data ? proyectarLimite(limite.data, monto, montoContadoEnLimite(original, limite.data)) : undefined
  const avisoLimite = proyeccion && (proyeccion.nivel === 'Alerta' || proyeccion.nivel === 'Excedido') ? describirLimite(proyeccion) : undefined
  const cantidadErrores = Object.keys(errors).length

  const cambiarTipo = (nuevo: TipoTransaccion) => {
    setValue('tipo', nuevo)
    // La categoría depende del tipo: al cambiarlo se vuelve a elegir (o se recupera la original al volver a su tipo).
    setValue('conceptoId', (nuevo === original?.tipo ? original.conceptoId : '') as unknown as number)
  }

  const alGuardar = ({ transaccion, estadoLimite }: TransaccionRegistrada) => {
    toast.success(
      editando
        ? `Transacción No. ${transaccion.id} actualizada. Los totales y el balance ya reflejan el cambio.`
        : `Transacción No. ${transaccion.id} registrada por ${formatMoneda(transaccion.monto)}.`,
    )
    if (estadoLimite && (estadoLimite.nivel === 'Excedido' || estadoLimite.nivel === 'Alerta')) {
      const { titulo, mensaje } = describirLimite(estadoLimite)
      toast.warning(titulo, { description: mensaje, duration: 8000 })
    }
    onClose()
  }

  const onSubmit = handleSubmit((valores) => {
    const opciones = { onSuccess: alGuardar, onError: (error: unknown) => manejarErrorDeFormulario(error, setError, CAMPOS) }
    const datos = {
      tipo: valores.tipo,
      conceptoId: valores.conceptoId,
      tipoPagoId: valores.tipoPagoId,
      fechaTransaccion: valores.fechaTransaccion,
      monto: valores.monto,
      numeroTarjeta: usaTarjeta && valores.numeroTarjeta ? valores.numeroTarjeta : null,
      comentario: valores.comentario || null,
    }

    if (original) {
      const edicion = { id: original.id, datos }
      if (esPropia) editarPropia.mutate(edicion, opciones)
      else editarComoAdmin.mutate(edicion, opciones)
    } else if (esPropia) {
      registrarPropia.mutate(datos, opciones)
    } else {
      registrarComoAdmin.mutate({ ...datos, usuarioId: valores.usuarioId }, opciones)
    }
  })

  return (
    <Modal
      open
      pantallaCompletaEnMovil
      onClose={onClose}
      title={original ? `Editar transacción No. ${original.id}` : 'Registrar transacción'}
      description={
        editando
          ? 'Corrija los datos necesarios y pulse «Guardar cambios». El balance, los totales y el resumen se recalculan automáticamente.'
          : 'Complete los datos del movimiento y pulse el botón «Registrar» al final del formulario.'
      }
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" form="transaccion-form" loading={guardando}>
            {editando ? 'Guardar cambios' : `Registrar ${esEgreso ? 'egreso' : 'ingreso'}`}
          </Button>
        </>
      }
    >
      <form id="transaccion-form" onSubmit={onSubmit} noValidate className="grid gap-4 sm:grid-cols-2">
        <p className="text-xs text-fg-muted sm:col-span-2">
          Los campos con{' '}
          <span className="font-semibold text-expense" aria-hidden>
            *
          </span>
          <span className="sr-only">asterisco</span> son obligatorios. Los marcados como (opcional) puede dejarlos en blanco.
        </p>

        {submitCount > 0 && cantidadErrores > 0 && (
          <div className="sm:col-span-2">
            <Alert tone="danger" title="Revise los datos antes de guardar">
              {cantidadErrores === 1 ? 'Hay 1 campo por corregir.' : `Hay ${cantidadErrores} campos por corregir.`} Cada uno indica en rojo qué debe cambiar.
            </Alert>
          </div>
        )}

        <fieldset className="sm:col-span-2">
          <legend className="mb-2 text-sm font-semibold text-fg">
            ¿Qué tipo de movimiento es?
            <span className="ml-0.5 text-expense" aria-hidden>
              *
            </span>
          </legend>
          <SegmentedControl<TipoTransaccion>
            label="Tipo de transacción"
            value={tipo}
            onChange={cambiarTipo}
            className="w-full sm:w-auto"
            options={[
              { value: 'Egreso', label: 'Egreso', icon: <ArrowUpRight className="size-4" />, activeClassName: 'text-expense' },
              { value: 'Ingreso', label: 'Ingreso', icon: <ArrowDownLeft className="size-4" />, activeClassName: 'text-income' },
            ]}
          />
          <ul className="mt-2 space-y-0.5 text-xs text-fg-muted">
            {DEFINICIONES.map((d) => (
              <li key={d.tipo} className={cn(d.tipo === tipo && 'text-fg')}>
                <strong className={d.clase}>{d.tipo}:</strong> {d.texto}
              </li>
            ))}
          </ul>
        </fieldset>

        {original || usuarioPropio ? (
          <Field label="Usuario" hint={editando ? 'El usuario de un movimiento no se puede cambiar.' : undefined}>
            {(props) => <Input {...props} value={original?.usuario ?? usuarioPropio?.nombre ?? ''} disabled readOnly />}
          </Field>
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

        <Field label="Fecha del movimiento" required error={errors.fechaTransaccion?.message} hint="Día en que ocurrió; no puede ser posterior a hoy.">
          {(props) => <Input {...props} {...register('fechaTransaccion')} type="date" max={hoyIso()} />}
        </Field>

        <Field
          label={`Categoría del ${esEgreso ? 'gasto' : 'ingreso'} (concepto)`}
          required
          error={errors.conceptoId?.message}
          className="sm:col-span-2"
          hint={
            <>
              {esEgreso ? '¿En qué se usó el dinero?' : '¿De dónde vino el dinero?'} Elija la opción que mejor lo describa; por ejemplo: {ejemplos}. Si no aparece, puede crearla en
              Catálogos › {esEgreso ? 'Egresos' : 'Ingresos'}.
            </>
          }
        >
          {(props) => (
            <Select
              // Al editar, las opciones pueden llegar después del valor: remontar el select al recibirlas lo deja marcado.
              key={conceptos ? 'con-opciones' : 'cargando'}
              {...props}
              {...register('conceptoId', {
                valueAsNumber: true,
                onChange: (event) => {
                  const egreso = esEgreso ? egresos.data?.find((e) => e.id === Number(event.target.value)) : undefined
                  if (egreso) setValue('tipoPagoId', egreso.tipoPagoDefectoId, { shouldValidate: true })
                },
              })}
            >
              <option value="">Seleccione una categoría…</option>
              {conceptos?.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.activo ? c.descripcion : `${c.descripcion} (inactivo)`}
                </option>
              ))}
            </Select>
          )}
        </Field>

        <Field
          label="Tipo de pago"
          required
          error={errors.tipoPagoId?.message}
          hint={esEgreso ? 'Cómo pagó. Se propone el habitual de la categoría elegida.' : 'Cómo recibió el dinero (efectivo, transferencia…).'}
        >
          {(props) => (
            <Select key={opcionesTipoPago ? 'con-opciones' : 'cargando'} {...props} {...register('tipoPagoId', { valueAsNumber: true })}>
              <option value="">Seleccione…</option>
              {opcionesTipoPago?.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.activo ? t.descripcion : `${t.descripcion} (inactivo)`}
                </option>
              ))}
            </Select>
          )}
        </Field>

        <Field label="Monto (RD$)" required error={errors.monto?.message} hint="Solo números; use punto para los centavos.">
          {(props) => <Input {...props} {...register('monto', { valueAsNumber: true })} type="number" inputMode="decimal" min={0.01} step="0.01" placeholder="Ej.: 1500.00" className="tabular" />}
        </Field>

        {usaTarjeta && (
          <Field
            label="No. de tarjeta"
            optional
            error={errors.numeroTarjeta?.message}
            className="sm:col-span-2"
            hint={
              original?.numeroTarjeta
                ? 'Se conserva la tarjeta registrada. Para cambiarla escriba el número completo; para quitarla, borre el campo.'
                : 'Se guarda enmascarada: solo se conservan los últimos 4 dígitos.'
            }
          >
            {(props) => (
              <div className="relative">
                <CreditCard className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" />
                <Input {...props} {...register('numeroTarjeta')} inputMode="numeric" autoComplete="cc-number" placeholder="4111 1111 1111 1111" className="pl-9" />
              </div>
            )}
          </Field>
        )}

        <Field label="Comentario" optional error={errors.comentario?.message} className="sm:col-span-2" hint="Una nota para recordar el detalle (máximo 500 caracteres).">
          {(props) => <Textarea {...props} {...register('comentario')} placeholder="Ej.: Compra semanal del supermercado" />}
        </Field>

        {avisoLimite && proyeccion && (
          <div className="sm:col-span-2">
            <Alert tone={avisoLimite.tono === 'danger' ? 'danger' : 'warning'} title={avisoLimite.titulo}>
              Con este egreso llegaría a {formatMoneda(proyeccion.totalEgresos)} de {formatMoneda(proyeccion.limite)} ({Math.round(proyeccion.porcentajeUtilizado)}%). Puede guardarlo de todas formas.
            </Alert>
          </div>
        )}
      </form>
    </Modal>
  )
}
