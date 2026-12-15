import type { CapacitorConfig } from '@capacitor/cli'

/**
 * Finora instalada en iOS (y en Android más adelante) con Capacitor. La app empaqueta el resultado de
 * `npm run build:movil` (dist/) y habla con la API por HTTPS a través del transporte nativo
 * (src/shared/api/transporteNativo.ts). Guía completa en docs/movil.md.
 */
const config: CapacitorConfig = {
  // Provisional: debe coincidir con el Bundle ID que se registre en Apple antes de firmar (FIO-02B).
  appId: 'io.github.eurisaquino.finora',
  appName: 'Finora',
  webDir: 'dist',
  // Sin server.url: la app instalada solo carga sus propios archivos, nunca páginas remotas.
  // Los registros del puente incluirían cuerpos financieros y cabeceras de sesión: desactivados también en Debug.
  loggingBehavior: 'none',
  ios: {
    // La interfaz llega hasta los bordes; los márgenes de la barra de estado los ponen las utilidades safe-area del CSS.
    contentInset: 'never',
  },
  plugins: {
    // Solo el transporte nativo usa HTTP y cookies nativos, con llamadas explícitas; fetch y document.cookie no se alteran.
    CapacitorHttp: { enabled: false },
    CapacitorCookies: { enabled: false },
  },
}

export default config
