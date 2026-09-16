import { Globe, Lock } from 'lucide-react'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { useUsuarios } from '@/features/usuarios/api'
import { Badge } from '@/shared/ui/Badge'
import type { Column } from '@/shared/ui/DataTable'
import { Alert } from '@/shared/ui/Feedback'
import { SegmentedControl, Select } from '@/shared/ui/Form'
import { nombrePropietario, type AlcanceCatalogo, type AutoriaCatalogo } from './api'

export const MENSAJE_SOLO_LECTURA = 'Catálogo global: solo un administrador puede modificarlo.'

export function AlcanceBadge({ autoria }: { autoria: AutoriaCatalogo }) {
  if (autoria.esGlobal) {
    return (
      <Badge tone="info" icon={<Globe className="size-3" aria-hidden />}>
        Global
      </Badge>
    )
  }

  return (
    <Badge tone="primary" icon={<Lock className="size-3" aria-hidden />}>
      {nombrePropietario(autoria) ?? 'Personal'}
    </Badge>
  )
}

/** Columnas de propiedad: el usuario ve si el registro es global o suyo; el administrador, el propietario y quién lo creó. */
export function columnasAutoria<T extends { autoria: AutoriaCatalogo }>(esAdmin: boolean): Column<T>[] {
  const alcance: Column<T> = {
    key: 'alcance',
    header: esAdmin ? 'Propietario' : 'Alcance',
    cell: (item) => (
      <div className="flex flex-col items-start gap-0.5">
        <AlcanceBadge autoria={item.autoria} />
        {esAdmin && item.autoria.propietarioUsuario && item.autoria.propietario && <span className="text-xs text-fg-muted">@{item.autoria.propietario}</span>}
      </div>
    ),
  }
  if (!esAdmin) return [alcance]

  return [
    alcance,
    {
      key: 'creadoPor',
      header: 'Creado por',
      cell: (item) => <span className="text-fg-muted">{item.autoria.creadoPor ? `@${item.autoria.creadoPor}` : 'Sistema'}</span>,
    },
  ]
}

interface FiltroAlcanceProps {
  alcance: AlcanceCatalogo
  onAlcanceChange: (alcance: AlcanceCatalogo) => void
  /** Usuario financiero propietario (solo administradores). */
  propietario?: number
  onPropietarioChange: (propietario: number | undefined) => void
}

export function FiltroAlcance({ alcance, onAlcanceChange, propietario, onPropietarioChange }: FiltroAlcanceProps) {
  const { esAdmin } = useAuth()
  const usuarios = useUsuarios(esAdmin)

  return (
    <>
      <SegmentedControl<AlcanceCatalogo>
        label="Filtrar por alcance"
        value={alcance}
        onChange={(valor) => {
          onAlcanceChange(valor)
          if (valor !== 'Personales') onPropietarioChange(undefined)
        }}
        options={[
          { value: 'Todos', label: 'Todos' },
          { value: 'Globales', label: 'Globales' },
          { value: 'Personales', label: esAdmin ? 'Personales' : 'Míos' },
        ]}
      />
      {esAdmin && (
        <Select
          aria-label="Filtrar por usuario propietario"
          className="w-full sm:w-56"
          value={propietario ?? ''}
          onChange={(e) => {
            const valor = Number(e.target.value) || undefined
            onPropietarioChange(valor)
            if (valor) onAlcanceChange('Personales')
          }}
        >
          <option value="">Todos los usuarios</option>
          {usuarios.data?.map((u) => (
            <option key={u.id} value={u.id}>
              {u.nombre}
            </option>
          ))}
        </Select>
      )}
    </>
  )
}

/** Explica en el formulario quién podrá ver el registro. */
export function AvisoPropiedad({ esAdmin, autoria }: { esAdmin: boolean; autoria?: AutoriaCatalogo }) {
  if (autoria) {
    return esAdmin && !autoria.esGlobal ? (
      <Alert tone="info">Está editando un catálogo personal de {nombrePropietario(autoria) ?? 'otro usuario'}. Solo ese usuario y los administradores lo ven.</Alert>
    ) : null
  }

  return (
    <Alert tone="info">
      {esAdmin
        ? 'Se creará como catálogo global: visible para todos los usuarios y modificable solo por administradores.'
        : 'Se creará como catálogo personal del usuario con el que inició sesión: ningún otro usuario podrá verlo, aunque comparta su cuenta.'}
    </Alert>
  )
}
