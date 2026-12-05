import { forwardRef, useId, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react'
import { cn } from '@/shared/lib/cn'

/* 8px, hairline #d2d2d7 y relleno Frost; el foco es un aro azul de 2px (DESIGN.md · Form Input). */
const controlBase =
  'w-full rounded-lg border border-border bg-bg px-3 text-base text-fg transition placeholder:text-fg-muted ' +
  'focus:border-primary focus:ring-1 focus:ring-primary focus:outline-none ' +
  'disabled:cursor-not-allowed disabled:bg-surface-muted disabled:text-fg-muted ' +
  'aria-[invalid=true]:border-expense aria-[invalid=true]:focus:ring-expense'

interface FieldProps {
  label: string
  error?: string
  hint?: ReactNode
  required?: boolean
  /** Marca el campo como "(opcional)" para distinguirlo de los obligatorios (*). */
  optional?: boolean
  className?: string
  children: (props: { id: string; 'aria-invalid': boolean; 'aria-describedby'?: string }) => ReactNode
}

/** Asocia etiqueta, ayuda y error al control de forma accesible. */
export function Field({ label, error, hint, required, optional, className, children }: FieldProps) {
  const id = useId()
  const descripcionId = error || hint ? `${id}-desc` : undefined

  return (
    <div className={cn('flex flex-col gap-1.5', className)}>
      <label htmlFor={id} className="text-sm font-semibold text-fg">
        {label}
        {required && (
          <span className="ml-0.5 text-expense" aria-hidden>
            *
          </span>
        )}
        {required && <span className="sr-only"> (obligatorio)</span>}
        {optional && <span className="ml-1 font-normal text-fg-muted">(opcional)</span>}
      </label>
      {children({ id, 'aria-invalid': Boolean(error), 'aria-describedby': descripcionId })}
      {(error || hint) && (
        <p id={descripcionId} className={cn('text-xs', error ? 'text-expense' : 'text-fg-muted')}>
          {error ?? hint}
        </p>
      )}
    </div>
  )
}

export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(function Input({ className, ...props }, ref) {
  return <input ref={ref} className={cn(controlBase, 'h-11', className)} {...props} />
})

export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement>>(function Select({ className, ...props }, ref) {
  return <select ref={ref} className={cn(controlBase, 'h-11 cursor-pointer pr-8', className)} {...props} />
})

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement>>(function Textarea({ className, ...props }, ref) {
  return <textarea ref={ref} className={cn(controlBase, 'min-h-24 py-2.5', className)} {...props} />
})

interface SegmentedOption<T extends string> {
  value: T
  label: string
  icon?: ReactNode
  activeClassName?: string
}

interface SegmentedControlProps<T extends string> {
  value: T
  onChange: (value: T) => void
  options: SegmentedOption<T>[]
  label: string
  className?: string
}

export function SegmentedControl<T extends string>({ value, onChange, options, label, className }: SegmentedControlProps<T>) {
  return (
    <div role="radiogroup" aria-label={label} className={cn('inline-flex rounded-full bg-surface-muted p-1', className)}>
      {options.map((option) => {
        const activo = option.value === value
        return (
          <button
            key={option.value}
            type="button"
            role="radio"
            aria-checked={activo}
            onClick={() => onChange(option.value)}
            className={cn(
              'inline-flex flex-1 cursor-pointer items-center justify-center gap-1.5 rounded-full px-3.5 py-1.5 text-sm whitespace-nowrap transition',
              'focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-primary',
              activo ? cn('bg-surface font-semibold text-fg ring-1 ring-border', option.activeClassName) : 'text-fg hover:bg-surface/60',
            )}
          >
            {option.icon}
            {option.label}
          </button>
        )
      })}
    </div>
  )
}

/* Pista azul al activar, gris Mist en reposo (3.7:1 sobre blanco); perilla siempre blanca, sin sombra. */
export function Switch({ checked, onChange, label, disabled }: { checked: boolean; onChange: (checked: boolean) => void; label: string; disabled?: boolean }) {
  return (
    <button
      type="button"
      role="switch"
      aria-checked={checked}
      aria-label={label}
      title={label}
      disabled={disabled}
      onClick={() => onChange(!checked)}
      className={cn(
        'relative inline-flex h-6 w-11 shrink-0 cursor-pointer items-center rounded-full transition-colors disabled:cursor-wait disabled:opacity-50',
        'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary',
        checked ? 'bg-primary' : 'bg-fg-subtle',
      )}
    >
      <span className={cn('inline-block size-5 rounded-full bg-white transition-transform', checked ? 'translate-x-5.5' : 'translate-x-0.5')} />
    </button>
  )
}
