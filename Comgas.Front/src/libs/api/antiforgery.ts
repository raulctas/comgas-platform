import { AxiosAdapter, AxiosError, AxiosHeaders, InternalAxiosRequestConfig } from 'axios';

/** Cabecera y ruta del token anti-falsificación de la API (ApiExtensions.AntiforgeryTokenPath). */
export const ANTIFORGERY_HEADER = 'X-XSRF-TOKEN';
export const ANTIFORGERY_PATH = '/antiforgery-token';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

/** El adaptador entrega el cuerpo sin transformar: JSON en texto (también en los errores). */
const parseBody = (data: unknown): unknown => {
  if (typeof data !== 'string') return data;
  try {
    return JSON.parse(data);
  } catch {
    return undefined;
  }
};

const isTokenRejected = (error: unknown) =>
  error instanceof AxiosError &&
  error.response?.status === 400 &&
  (parseBody(error.response.data) as { code?: string } | undefined)?.code ===
    'AntiforgeryTokenInvalid';

/** Abrir o cerrar sesión, o crear la cuenta (que la abre), cambia el usuario al que va ligado el token: hay que pedir otro. */
const SESSION_PATH = /^\/(sessions(\/|$)|accounts$)/;

/**
 * Envuelve el adaptador de red: toda petición que cambia datos lleva el token de
 * GET ~/antiforgery-token en X-XSRF-TOKEN, como exige la API (la cookie que lo
 * acompaña la pone la propia API). El token se pide una vez y se reutiliza; si la API
 * lo rechaza (caducó o cambió la cookie), se pide otro y se repite la petición una vez.
 * Tras abrir o cerrar sesión se descarta, porque la API lo liga al usuario de la sesión.
 */
export const withAntiforgery = (networkAdapter: AxiosAdapter): AxiosAdapter => {
  let token: Promise<string> | null = null;

  const fetchToken = (config: InternalAxiosRequestConfig) => {
    token ??= Promise.resolve(
      networkAdapter({
        ...config,
        method: 'get',
        url: ANTIFORGERY_PATH,
        params: undefined,
        data: undefined,
        headers: new AxiosHeaders({ Accept: 'application/json' }),
      }),
    )
      // El adaptador entrega el cuerpo sin transformar: JSON en texto.
      .then(({ data }) => {
        const body = parseBody(data) as { token?: unknown } | undefined;
        if (typeof body?.token !== 'string' || body.token === '') {
          throw new Error('La API no ha devuelto el token anti-falsificación');
        }
        return body.token;
      })
      .catch((error: unknown) => {
        token = null;
        throw error;
      });
    return token;
  };

  const send = async (config: InternalAxiosRequestConfig) => {
    const headers = AxiosHeaders.from(config.headers);
    headers.set(ANTIFORGERY_HEADER, await fetchToken(config));
    const response = await networkAdapter({ ...config, headers });
    if (SESSION_PATH.test(config.url ?? '')) {
      token = null;
    }
    return response;
  };

  return async (config) => {
    if (SAFE_METHODS.has((config.method ?? 'get').toUpperCase())) {
      return networkAdapter(config);
    }
    try {
      return await send(config);
    } catch (error) {
      if (!isTokenRejected(error)) throw error;
      token = null;
      return send(config);
    }
  };
};
