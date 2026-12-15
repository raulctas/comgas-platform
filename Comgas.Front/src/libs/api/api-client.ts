import axios, { AxiosInstance } from 'axios';
import i18n from 'i18next';

import { ApiError } from './api-error';
import { createHybridAdapter, mockAdapter } from './mock/mock-adapter';

export type ApiMode = 'mock' | 'api';

/**
 * Modo de la capa de datos: `mock` (por defecto) o `api`. En modo `api`, durante la fase 2,
 * solo van a la red las rutas que la API ya sirve (LIVE_ROUTES); el resto sigue simulado.
 */
export const API_MODE: ApiMode = import.meta.env.VITE_API_MODE === 'api' ? 'api' : 'mock';

interface CreateApiClientOptions {
  mode?: ApiMode;
  baseURL?: string;
  /** Idioma que se envía en Accept-Language; por defecto, el activo en i18next. */
  getLanguage?: () => string | undefined;
}

/**
 * Crea el cliente HTTP de la web. Toda llamada a la API pasa por aquí (Diseño de la
 * web, Capa de datos): envía el idioma, manda las cookies de sesión y convierte los
 * errores en ApiError. En modo `mock` no sale a la red: responde el adaptador simulado.
 */
export const createApiClient = ({
  mode = API_MODE,
  baseURL = import.meta.env.VITE_API_URL ?? '/api',
  getLanguage = () => i18n.resolvedLanguage ?? i18n.language,
}: CreateApiClientOptions = {}): AxiosInstance => {
  const client = axios.create({
    baseURL,
    withCredentials: true,
    timeout: 20_000,
    headers: { Accept: 'application/json' },
    adapter: mode === 'mock' ? mockAdapter : createHybridAdapter(),
  });

  client.interceptors.request.use((config) => {
    const language = getLanguage();
    if (language) {
      config.headers.set('Accept-Language', language);
    }
    return config;
  });

  client.interceptors.response.use(
    (response) => response,
    (error: unknown) => Promise.reject(ApiError.from(error)),
  );

  return client;
};

/** Cliente único de la web. */
export const apiClient = createApiClient();
