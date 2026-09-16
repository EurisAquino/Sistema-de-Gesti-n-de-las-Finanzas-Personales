import { Compass } from 'lucide-react'
import { Link } from 'react-router'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { EmptyState } from '@/shared/ui/Feedback'

export function NotFoundPage() {
  return (
    <Card className="mx-auto mt-10 max-w-lg">
      <EmptyState
        icon={<Compass className="size-6" />}
        title="Página no encontrada"
        description="La dirección no existe o fue movida."
        action={
          <Link to="/">
            <Button>Ir al resumen</Button>
          </Link>
        }
      />
    </Card>
  )
}
