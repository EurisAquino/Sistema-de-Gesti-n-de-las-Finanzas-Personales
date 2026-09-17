import { useEffect, useState } from 'react'
import { Bar, BarChart, CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { formatMoneda, formatMonedaCompacta } from '@/shared/lib/format'

interface ColoresGrafico {
  ingreso: string
  egreso: string
  linea: string
  grid: string
  texto: string
  cursor: string
}

function leerColores(): ColoresGrafico {
  const estilos = getComputedStyle(document.documentElement)
  const variable = (nombre: string) => estilos.getPropertyValue(nombre).trim()
  return {
    ingreso: variable('--chart-income'),
    egreso: variable('--chart-expense'),
    linea: variable('--info'),
    grid: variable('--border'),
    texto: variable('--fg-muted'),
    cursor: variable('--surface-muted'),
  }
}

/** Recharts necesita colores concretos; se leen de los tokens CSS y se actualizan al cambiar el tema. */
function useColoresGrafico(): ColoresGrafico {
  const [colores, setColores] = useState(leerColores)

  useEffect(() => {
    const observer = new MutationObserver(() => setColores(leerColores()))
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ['class'] })
    return () => observer.disconnect()
  }, [])

  return colores
}

interface EntradaTooltip {
  name?: string | number
  value?: unknown
  color?: string
}

function TooltipMoneda({ active, payload, label }: { active?: boolean; payload?: readonly EntradaTooltip[]; label?: string | number }) {
  if (!active || !payload?.length) return null
  return (
    <div className="rounded-lg border border-border bg-surface px-3 py-2 text-xs shadow-overlay">
      <p className="mb-1 font-semibold text-fg">{label}</p>
      {payload.map((item) => (
        <p key={String(item.name)} className="flex items-center gap-2 text-fg-muted">
          <span className="size-2.5 rounded-sm" style={{ backgroundColor: item.color }} aria-hidden />
          {item.name}: <span className="tabular font-medium text-fg">{formatMoneda(Number(item.value))}</span>
        </p>
      ))}
    </div>
  )
}

export interface PuntoIngresosEgresos {
  etiqueta: string
  ingresos: number
  egresos: number
}

export function IngresosEgresosChart({ datos, altura = 280 }: { datos: PuntoIngresosEgresos[]; altura?: number }) {
  const colores = useColoresGrafico()

  return (
    <ResponsiveContainer width="100%" height={altura}>
      <BarChart data={datos} barGap={2} barCategoryGap="28%" margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
        <CartesianGrid vertical={false} stroke={colores.grid} strokeDasharray="3 3" />
        <XAxis dataKey="etiqueta" tickLine={false} axisLine={false} tick={{ fill: colores.texto, fontSize: 12 }} />
        <YAxis tickLine={false} axisLine={false} width={72} tick={{ fill: colores.texto, fontSize: 12 }} tickFormatter={(valor: number) => formatMonedaCompacta(valor)} />
        <Tooltip cursor={{ fill: colores.cursor }} content={(props) => <TooltipMoneda {...props} />} />
        <Legend verticalAlign="top" align="right" iconType="square" iconSize={10} wrapperStyle={{ fontSize: 12, paddingBottom: 12, color: colores.texto }} />
        <Bar dataKey="ingresos" name="Ingresos" fill={colores.ingreso} radius={[4, 4, 0, 0]} maxBarSize={28} />
        <Bar dataKey="egresos" name="Egresos" fill={colores.egreso} radius={[4, 4, 0, 0]} maxBarSize={28} />
      </BarChart>
    </ResponsiveContainer>
  )
}

export function BalanceChart({ datos, altura = 260 }: { datos: { etiqueta: string; balance: number }[]; altura?: number }) {
  const colores = useColoresGrafico()

  return (
    <ResponsiveContainer width="100%" height={altura}>
      <LineChart data={datos} margin={{ top: 8, right: 16, bottom: 0, left: 8 }}>
        <CartesianGrid vertical={false} stroke={colores.grid} strokeDasharray="3 3" />
        <XAxis dataKey="etiqueta" tickLine={false} axisLine={false} tick={{ fill: colores.texto, fontSize: 12 }} />
        <YAxis tickLine={false} axisLine={false} width={72} tick={{ fill: colores.texto, fontSize: 12 }} tickFormatter={(valor: number) => formatMonedaCompacta(valor)} />
        <Tooltip cursor={{ stroke: colores.grid }} content={(props) => <TooltipMoneda {...props} />} />
        <Line type="monotone" dataKey="balance" name="Balance al corte" stroke={colores.linea} strokeWidth={2} dot={{ r: 4, strokeWidth: 2 }} activeDot={{ r: 6 }} />
      </LineChart>
    </ResponsiveContainer>
  )
}

/** Ranking de montos por categoría con barras horizontales de un solo color (magnitud, no identidad). */
export function RankingBarras({ datos, total }: { datos: { id: number; descripcion: string; total: number }[]; total: number }) {
  return (
    <ul className="space-y-3">
      {datos.map((item) => {
        const porcentaje = total > 0 ? (item.total / total) * 100 : 0
        return (
          <li key={`${item.id}-${item.descripcion}`} title={`${item.descripcion}: ${formatMoneda(item.total)}`}>
            <div className="mb-1 flex items-baseline justify-between gap-2 text-sm">
              <span className="truncate font-medium text-fg">{item.descripcion}</span>
              <span className="tabular shrink-0 text-fg-muted">
                {formatMoneda(item.total)} <span className="text-xs">· {Math.round(porcentaje)}%</span>
              </span>
            </div>
            <div className="h-2 overflow-hidden rounded-full bg-surface-muted">
              <div className="h-full rounded-full bg-chart-expense" style={{ width: `${porcentaje}%` }} />
            </div>
          </li>
        )
      })}
    </ul>
  )
}
