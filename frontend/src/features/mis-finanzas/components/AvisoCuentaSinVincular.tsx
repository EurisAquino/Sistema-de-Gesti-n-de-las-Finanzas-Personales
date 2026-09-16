import { Link2Off } from 'lucide-react'
import { mensajeDeError } from '@/shared/api/httpClient'
import { Card } from '@/shared/ui/Card'
import { EmptyState } from '@/shared/ui/Feedback'

export function AvisoCuentaSinVincular({ error }: { error: unknown }) {
  return (
    <Card className="mx-auto mt-6 max-w-lg">
      <EmptyState icon={<Link2Off className="size-6" />} title="Aún no tiene datos financieros vinculados" description={mensajeDeError(error)} />
    </Card>
  )
}
