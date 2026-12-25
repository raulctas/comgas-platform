import axios, { AxiosAdapter, AxiosError, AxiosResponse, InternalAxiosRequestConfig } from 'axios';

import { withAntiforgery } from '../antiforgery';

import { MOCK_ROUTES, MockResponse } from './mock-routes';

const DEFAULT_DELAY_MS = 300;

const mockDelay = () => {
  if (import.meta.env.MODE === 'test') return 0;
  const configured = Number(import.meta.env.VITE_MOCK_DELAY_MS);
  return Number.isFinite(configured) && configured >= 0 ? configured : DEFAULT_DELAY_MS;
};

const wait = (milliseconds: number) =>
  new Promise((resolve) => {
    setTimeout(resolve, milliseconds);
  });

/** Ruta sin la base (`/api`) ni la querystring: `/provinces/123/municipalities`. */
const pathOf = (config: InternalAxiosRequestConfig) => {
  const url = new URL(config.url ?? '', 'http://mock.local/');
  const base = (config.baseURL ?? '').replace(/\/$/, '');
  const path =
    url.pathname.startsWith(base) && base !== '' ? url.pathname.slice(base.length) : url.pathname;
  return { path: path || '/', query: url.searchParams };
};

/** Une los parámetros de axios (`params`) con los que vengan en la URL. */
const queryOf = (config: InternalAxiosRequestConfig, fromUrl: URLSearchParams) => {
  const query = new URLSearchParams(fromUrl);
  Object.entries((config.params ?? {}) as Record<string, unknown>).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      query.set(key, String(value));
    }
  });
  return query;
};

const toResponse = (config: InternalAxiosRequestConfig, result: MockResponse): AxiosResponse => ({
  data: result.data,
  status: result.status,
  statusText: String(result.status),
  headers: { 'x-trace-id': 'mock-trace-id' },
  config,
});

/**
 * Adaptador de axios para el modo simulado: resuelve la petición con las rutas de
 * mock-routes.ts y los datos de src/data, con un pequeño retraso para que se vean
 * los estados de carga. Una ruta que no existe responde 404 como la API.
 */
export const mockAdapter: AxiosAdapter = async (config) => {
  const { path, query } = pathOf(config);
  const method = (config.method ?? 'get').toUpperCase();

  await wait(mockDelay());

  for (const route of MOCK_ROUTES) {
    if (route.method !== method) continue;
    const match = route.pattern.exec(path);
    if (!match) continue;

    const body: unknown = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
    const result = route.handle({
      params: match.groups ?? {},
      query: queryOf(config, query),
      body,
    });
    const response = toResponse(config, result);
    if (result.status >= 400) {
      throw new AxiosError(
        `Mock ${result.status}`,
        String(result.status),
        config,
        undefined,
        response,
      );
    }
    return response;
  }

  const notFound = toResponse(config, {
    status: 404,
    data: { status: 404, title: 'Not Found', traceId: 'mock-trace-id' },
  });
  throw new AxiosError('Mock 404', 'ERR_BAD_REQUEST', config, undefined, notFound);
};

/**
 * Rutas que ya sirve la API real (fase 2). En modo `api` van a la red; el resto sigue
 * simulado hasta que su tarea las lleve a la API. Al terminar la fase 2, se quitan.
 */
export const LIVE_ROUTES: { method: string; pattern: RegExp }[] = [
  { method: 'GET', pattern: /^\/products(\/[\w-]+)?$/ },
  { method: 'GET', pattern: /^\/provinces(\/[\w-]+\/municipalities)?$/ },
  { method: 'GET', pattern: /^\/pickup-points$/ },
  { method: 'POST', pattern: /^\/orders$/ },
  { method: 'GET', pattern: /^\/orders(\/[\w-]+)?$/ },
  { method: 'GET', pattern: /^\/orders\/[\w-]+\/pickup-code$/ },
  { method: 'POST', pattern: /^\/orders\/[\w-]+\/payments$/ },
  { method: 'PUT', pattern: /^\/fake-payments\/[\w-]+\/result$/ },
  { method: 'POST', pattern: /^\/sessions$/ },
  { method: 'DELETE', pattern: /^\/sessions\/current$/ },
  { method: 'GET', pattern: /^\/accounts\/me$/ },
  { method: 'PUT', pattern: /^\/accounts\/me\/profile$/ },
  { method: 'POST', pattern: /^\/accounts\/me\/two-factor$/ },
  { method: 'POST', pattern: /^\/password-resets$/ },
  { method: 'PUT', pattern: /^\/password-resets$/ },
  { method: 'POST', pattern: /^\/accounts$/ },
  { method: 'GET', pattern: /^\/accounts\/me\/(purchase-options|contacts)$/ },
  { method: 'POST', pattern: /^\/accounts\/me\/contacts$/ },
  { method: 'PUT', pattern: /^\/accounts\/me\/contacts\/[\w-]+$/ },
  { method: 'DELETE', pattern: /^\/accounts\/me\/contacts\/[\w-]+$/ },
  { method: 'POST', pattern: /^\/accounts\/email-confirmations(\/resend)?$/ },
  { method: 'GET', pattern: /^\/management\/orders(\/[\w-]+)?$/ },
  { method: 'GET', pattern: /^\/management\/(customers|staff-members|municipalities)$/ },
  { method: 'GET', pattern: /^\/management\/contracts\/[\w-]+$/ },
  { method: 'PUT', pattern: /^\/management\/contracts\/[\w-]+$/ },
  { method: 'POST', pattern: /^\/management\/contracts\/[\w-]+\/status-changes$/ },
  { method: 'PUT', pattern: /^\/management\/municipalities\/[\w-]+\/coverage$/ },
  { method: 'GET', pattern: /^\/management\/pickup-points$/ },
  { method: 'POST', pattern: /^\/management\/pickup-points$/ },
  { method: 'PUT', pattern: /^\/management\/pickup-points\/[\w-]+$/ },
  { method: 'GET', pattern: /^\/management\/products(\/changes)?$/ },
  { method: 'PUT', pattern: /^\/management\/products\/[\w-]+$/ },
  {
    method: 'POST',
    pattern:
      /^\/management\/orders\/[\w-]+\/(status-changes|notes|contact-attempts|deliveries|cylinder-replacements|cancellations|refunds)$/,
  },
  { method: 'POST', pattern: /^\/management\/pickup-codes\/verifications$/ },
];

export const isLiveRoute = (config: InternalAxiosRequestConfig) => {
  const { path } = pathOf(config);
  const method = (config.method ?? 'get').toUpperCase();
  return LIVE_ROUTES.some((route) => route.method === method && route.pattern.test(path));
};

/**
 * Adaptador del modo `api` mientras dura la fase 2: las rutas de LIVE_ROUTES van a la
 * API real con el adaptador normal de axios (y el token anti-falsificación en lo que
 * cambia datos); las demás, al simulado.
 */
export const createHybridAdapter = (
  networkAdapter: AxiosAdapter = axios.getAdapter(axios.defaults.adapter),
): AxiosAdapter => {
  const network = withAntiforgery(networkAdapter);
  return (config) => (isLiveRoute(config) ? network(config) : mockAdapter(config));
};
