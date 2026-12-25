import axios, { AxiosAdapter, AxiosInstance } from 'axios';
import i18n from 'i18next';

import { withAntiforgery } from './antiforgery';
import { ApiError } from './api-error';

type ApiMode = 'mock' | 'api';

/** Modo de la capa de datos: `mock` (por defecto), con datos simulados, o `api`, la API real. */
const API_MODE: ApiMode = import.meta.env.VITE_API_MODE === 'api' ? 'api' : 'mock';

/** Los datos simulados solo se descargan en modo `mock`: la web publicada no los lleva en su paquete. */
const lazyMockAdapter: AxiosAdapter = async (config) => {
  const { mockAdapter } = await import('./mock/mock-adapter');
  return mockAdapter(config);
};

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
    adapter:
      mode === 'mock' ? lazyMockAdapter : withAntiforgery(axios.getAdapter(axios.defaults.adapter)),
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
