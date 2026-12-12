/// <reference types="vite/client" />

/** Versión de los textos, una por build (vite.config.ts). */
declare const __LOCALES_VERSION__: string;

interface ImportMetaEnv {
  /** `mock`: datos simulados de src/data (fase 1). `api`: la API real (fase 2). Por defecto, `mock`. */
  readonly VITE_API_MODE?: 'mock' | 'api';
  /** Dirección de la API en modo `api`. Por defecto, `/api` (mismo dominio, detrás de Nginx). */
  readonly VITE_API_URL?: string;
  /** Retraso simulado de las respuestas en modo `mock`, en milisegundos. Por defecto, 300. */
  readonly VITE_MOCK_DELAY_MS?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
