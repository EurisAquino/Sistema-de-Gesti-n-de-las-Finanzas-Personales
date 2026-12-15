import type { ReactNode } from 'react'
import { ArrowDown, ArrowUp, ChevronLeft, ChevronRight } from 'lucide-react'
import { cn } from '@/shared/lib/cn'
import { EmptyState, Skeleton } from './Feedback'

export interface Column<T> {
  key: string
  header: ReactNode
  cell: (row: T) => ReactNode
  align?: 'left' | 'right' | 'center'
  className?: string
  sortable?: boolean
}

export interface SortState {
  key: string
  descending: boolean
}

interface DataTableProps<T> {
  columns: Column<T>[]
  rows: T[] | undefined
  rowKey: (row: T) => string | number
  loading?: boolean
  empty?: ReactNode
  onRowClick?: (row: T) => void
  sort?: SortState
  onSortChange?: (sort: SortState) => void
  footer?: ReactNode
}

const alineacion = { left: 'text-left', right: 'text-right', center: 'text-center' }

export function DataTable<T>({ columns, rows, rowKey, loading, empty, onRowClick, sort, onSortChange, footer }: DataTableProps<T>) {
  return (
    // relative: los textos sr-only (position: absolute) deben quedar dentro del recorte; si no, ensanchan la página en móvil.
    <div className="relative overflow-x-auto">
      <table className="w-full min-w-[640px] border-collapse text-sm">
        <thead>
          <tr className="border-b border-border bg-bg/60">
            {columns.map((col) => {
              const activo = sort?.key === col.key
              const contenido = (
                <>
                  {col.header}
                  {col.sortable && activo && (sort.descending ? <ArrowDown className="size-3.5" /> : <ArrowUp className="size-3.5" />)}
                </>
              )
              return (
                <th
                  key={col.key}
                  scope="col"
                  aria-sort={activo ? (sort.descending ? 'descending' : 'ascending') : undefined}
                  className={cn('caption px-4 py-3 text-fg-muted', alineacion[col.align ?? 'left'], col.className)}
                >
                  {col.sortable && onSortChange ? (
                    <button
                      type="button"
                      className={cn('inline-flex cursor-pointer items-center gap-1 hover:text-fg', activo && 'text-fg')}
                      onClick={() => onSortChange({ key: col.key, descending: activo ? !sort.descending : true })}
                    >
                      {contenido}
                    </button>
                  ) : (
                    contenido
                  )}
                </th>
              )
            })}
          </tr>
        </thead>
        <tbody>
          {loading &&
            Array.from({ length: 5 }, (_, i) => (
              <tr key={i} className="border-b border-border last:border-0">
                {columns.map((col) => (
                  <td key={col.key} className="px-4 py-3.5">
                    <Skeleton className="h-4 w-full max-w-40" />
                  </td>
                ))}
              </tr>
            ))}

          {!loading &&
            rows?.map((row) => (
              <tr
                key={rowKey(row)}
                onClick={onRowClick ? () => onRowClick(row) : undefined}
                className={cn('border-b border-border transition-colors last:border-0 hover:bg-bg/70', onRowClick && 'cursor-pointer')}
              >
                {columns.map((col) => (
                  <td key={col.key} className={cn('px-4 py-3 align-middle', alineacion[col.align ?? 'left'], col.className)}>
                    {col.cell(row)}
                  </td>
                ))}
              </tr>
            ))}
        </tbody>
      </table>

      {!loading && rows?.length === 0 && (empty ?? <EmptyState title="Sin resultados" description="No hay registros que coincidan con los filtros." />)}
      {footer}
    </div>
  )
}

interface PaginationProps {
  page: number
  totalPages: number
  totalItems: number
  onPageChange: (page: number) => void
}

export function Pagination({ page, totalPages, totalItems, onPageChange }: PaginationProps) {
  if (totalItems === 0) return null

  return (
    <div className="flex items-center justify-between gap-4 border-t border-border px-4 py-3 text-sm text-fg-muted">
      <span className="tabular">
        {totalItems} registro{totalItems === 1 ? '' : 's'} · página {page} de {Math.max(totalPages, 1)}
      </span>
      <div className="flex gap-2">
        {/* En pantallas táctiles angostas los botones crecen a 44 px, el objetivo táctil mínimo. */}
        <button
          type="button"
          aria-label="Página anterior"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
          className="inline-flex size-9 cursor-pointer items-center justify-center rounded-full border border-border bg-surface transition-colors hover:bg-surface-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:cursor-not-allowed disabled:opacity-40 max-md:size-11"
        >
          <ChevronLeft className="size-4" />
        </button>
        <button
          type="button"
          aria-label="Página siguiente"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
          className="inline-flex size-9 cursor-pointer items-center justify-center rounded-full border border-border bg-surface transition-colors hover:bg-surface-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:cursor-not-allowed disabled:opacity-40 max-md:size-11"
        >
          <ChevronRight className="size-4" />
        </button>
      </div>
    </div>
  )
}
