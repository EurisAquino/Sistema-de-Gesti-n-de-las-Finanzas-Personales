import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { Loader2 } from 'lucide-react'
import { cn } from '@/shared/lib/cn'

type Variante = 'primary' | 'secondary' | 'outline' | 'ghost' | 'danger'
type Tamano = 'sm' | 'md'

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variante
  size?: Tamano
  loading?: boolean
  icon?: ReactNode
}

/*
 * Píldora en todas las variantes, sin sombra (DESIGN.md · Filled/Outlined Pill Button).
 * `primary` es el único relleno azul; `secondary` es su pareja con contorno, para no apilar
 * dos botones rellenos. `outline` es la acción terciaria neutra.
 */
const variantes: Record<Variante, string> = {
  primary: 'bg-primary text-primary-fg hover:bg-primary-hover',
  secondary: 'border border-link text-link hover:bg-link/5',
  outline: 'border border-border text-fg hover:bg-surface-muted',
  ghost: 'text-fg-muted hover:bg-surface-muted hover:text-fg',
  danger: 'bg-expense text-expense-fg hover:brightness-110',
}

/* md = 17px con relleno 11px·15px (≈44px, también el objetivo táctil mínimo); sm = 14px con 8px·15px. */
const tamanos: Record<Tamano, string> = {
  sm: 'h-9 gap-1.5 px-[15px] text-sm',
  md: 'min-h-11 gap-2 px-[15px] py-[11px] text-base',
}

export function Button({ variant = 'primary', size = 'md', loading, icon, className, children, disabled, type = 'button', ...props }: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled || loading}
      className={cn(
        'inline-flex shrink-0 cursor-pointer items-center justify-center rounded-full font-normal whitespace-nowrap transition-colors',
        'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:cursor-not-allowed disabled:opacity-50',
        variantes[variant],
        tamanos[size],
        className,
      )}
      {...props}
    >
      {loading ? <Loader2 className="size-4 animate-spin" aria-hidden /> : icon}
      {children}
    </button>
  )
}

export function IconButton({ label, className, ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { label: string }) {
  return (
    <button
      type="button"
      aria-label={label}
      title={label}
      className={cn(
        'inline-flex size-9 cursor-pointer items-center justify-center rounded-full text-fg-muted transition-colors hover:bg-surface-muted hover:text-fg',
        'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
      {...props}
    />
  )
}
