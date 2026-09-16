import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { toast } from 'sonner'
import { cuentasQuery } from '@/features/admin/users/api/users.api'
import { nombreCompleto } from '@/features/auth/session'
import { mensajeDeError } from '@/shared/api/httpClient'
import { Button } from '@/shared/ui/Button'
import { Alert } from '@/shared/ui/Feedback'
import { Field, Select } from '@/shared/ui/Form'
import { Modal } from '@/shared/ui/Modal'
import { useVincularCuenta, type Usuario } from './api'

interface VincularCuentaDialogProps {
  usuario: Usuario
  /** Todos los usuarios financieros, para indicar qué otros usuarios comparten cada cuenta. */
  usuarios: Usuario[]
  onClose: () => void
}

export function VincularCuentaDialog({ usuario, usuarios, onClose }: VincularCuentaDialogProps) {
  const [cuentaId, setCuentaId] = useState(usuario.cuentaId ?? '')
  const { data: cuentas, isLoading } = useQuery(cuentasQuery({}))
  const vincular = useVincularCuenta()

  // Una cuenta puede tener varios usuarios financieros: al iniciar sesión elige con cuál trabajar.
  const otrosUsuarios = (id: string) => usuarios.filter((u) => u.cuentaId === id && u.id !== usuario.id).map((u) => u.nombre)
  const compartidaCon = cuentaId ? otrosUsuarios(cuentaId) : []

  const guardar = () =>
    vincular.mutate(
      { id: usuario.id, cuentaId: cuentaId || null },
      {
        onSuccess: () => {
          toast.success(cuentaId ? 'Cuenta vinculada.' : 'Cuenta desvinculada.')
          onClose()
        },
        onError: (error) => toast.error(mensajeDeError(error)),
      },
    )

  return (
    <Modal
      open
      onClose={onClose}
      title="Cuenta de acceso"
      description={`Titular de los datos financieros de ${usuario.nombre}.`}
      size="sm"
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button onClick={guardar} loading={vincular.isPending} disabled={cuentaId === (usuario.cuentaId ?? '')}>
            Guardar
          </Button>
        </>
      }
    >
      <div className="grid gap-4">
        <Alert tone="info">
          La cuenta vinculada podrá consultar y registrar las transacciones, los cortes y los catálogos personales de este usuario. Una cuenta puede tener varios
          usuarios: al iniciar sesión elegirá con cuál trabajar y solo verá los datos de ese usuario.
        </Alert>
        <Field label="Cuenta">
          {(props) => (
            <Select {...props} value={cuentaId} onChange={(e) => setCuentaId(e.target.value)} disabled={isLoading}>
              <option value="">Sin cuenta vinculada</option>
              {cuentas?.map((c) => {
                const otros = otrosUsuarios(c.id)
                return (
                  <option key={c.id} value={c.id}>
                    {nombreCompleto(c)} (@{c.userName}){otros.length > 0 ? ` · también: ${otros.join(', ')}` : ''}
                    {!c.isActive ? ' · inactiva' : ''}
                  </option>
                )
              })}
            </Select>
          )}
        </Field>
        {compartidaCon.length > 0 && (
          <Alert tone="warning">
            Esta cuenta ya está vinculada a {compartidaCon.join(', ')}. Al iniciar sesión deberá seleccionar con qué usuario desea continuar.
          </Alert>
        )}
      </div>
    </Modal>
  )
}
