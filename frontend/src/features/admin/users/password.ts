const MAYUSCULAS = 'ABCDEFGHJKLMNPQRSTUVWXYZ'
const MINUSCULAS = 'abcdefghijkmnopqrstuvwxyz'
const DIGITOS = '23456789'
const SIMBOLOS = '!@#$%*?-_'

function indiceAleatorio(maximo: number): number {
  return crypto.getRandomValues(new Uint32Array(1))[0] % maximo
}

const caracterAleatorio = (conjunto: string) => conjunto[indiceAleatorio(conjunto.length)]

/**
 * Contraseña temporal para crear o restablecer una cuenta. Se genera en el navegador con un generador
 * criptográfico, solo vive en el formulario y nunca se guarda ni se registra.
 */
export function generarPasswordTemporal(longitud = 16): string {
  const todos = MAYUSCULAS + MINUSCULAS + DIGITOS + SIMBOLOS
  const caracteres = [
    caracterAleatorio(MAYUSCULAS),
    caracterAleatorio(MINUSCULAS),
    caracterAleatorio(DIGITOS),
    caracterAleatorio(SIMBOLOS),
    ...Array.from({ length: Math.max(longitud, 8) - 4 }, () => caracterAleatorio(todos)),
  ]

  for (let i = caracteres.length - 1; i > 0; i--) {
    const j = indiceAleatorio(i + 1)
    ;[caracteres[i], caracteres[j]] = [caracteres[j], caracteres[i]]
  }

  return caracteres.join('')
}

/** Misma política que aplica la API (ASP.NET Core Identity); la API la vuelve a validar. */
export function cumplePoliticaPassword(password: string): boolean {
  return (
    password.length >= 8 &&
    password.length <= 128 &&
    /[A-Z]/.test(password) &&
    /[a-z]/.test(password) &&
    /\d/.test(password) &&
    /[^A-Za-z0-9]/.test(password)
  )
}
