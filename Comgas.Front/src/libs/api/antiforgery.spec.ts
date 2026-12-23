import { AxiosAdapter, AxiosError, AxiosHeaders, InternalAxiosRequestConfig } from 'axios';

import { ANTIFORGERY_HEADER, ANTIFORGERY_PATH, withAntiforgery } from './antiforgery';

const config = (method: string, url: string): InternalAxiosRequestConfig => ({
  method,
  url,
  baseURL: '/api',
  headers: new AxiosHeaders(),
});

const ok = (request: InternalAxiosRequestConfig, data: unknown) => ({
  data,
  status: 200,
  statusText: 'OK',
  headers: {},
  config: request,
});

/** Red falsa: entrega tokens t1, t2… y guarda lo que recibe cada petición. */
const fakeNetwork = (reject?: (request: InternalAxiosRequestConfig) => AxiosError | undefined) => {
  const sent: InternalAxiosRequestConfig[] = [];
  let tokens = 0;
  const adapter = vi.fn<AxiosAdapter>(async (request) => {
    sent.push(request);
    if (request.url === ANTIFORGERY_PATH) {
      tokens += 1;
      // Como el adaptador real: el cuerpo llega en texto, sin convertir.
      return ok(request, JSON.stringify({ token: `t${tokens}` }));
    }
    const error = reject?.(request);
    if (error) throw error;
    return ok(request, { done: true });
  });
  return { adapter, sent };
};

const rejected = (request: InternalAxiosRequestConfig, code: string, body?: string) =>
  new AxiosError('Bad Request', 'ERR_BAD_REQUEST', request, undefined, {
    data: body ?? { code },
    status: 400,
    statusText: 'Bad Request',
    headers: {},
    config: request,
  });

describe('withAntiforgery', () => {
  it('las lecturas van sin token y sin pedirlo', async () => {
    const { adapter, sent } = fakeNetwork();

    await withAntiforgery(adapter)(config('get', '/products'));

    expect(sent.map((request) => request.url)).toEqual(['/products']);
    expect(AxiosHeaders.from(sent[0].headers).has(ANTIFORGERY_HEADER)).toBe(false);
  });

  it('lo que cambia datos pide el token una vez y lo envía en X-XSRF-TOKEN', async () => {
    const { adapter, sent } = fakeNetwork();
    const network = withAntiforgery(adapter);

    await network(config('post', '/contracts'));
    await network(config('post', '/contracts'));

    expect(sent.map((request) => `${request.method} ${request.url}`)).toEqual([
      'get /antiforgery-token',
      'post /contracts',
      'post /contracts',
    ]);
    expect(AxiosHeaders.from(sent[1].headers).get(ANTIFORGERY_HEADER)).toBe('t1');
    expect(AxiosHeaders.from(sent[2].headers).get(ANTIFORGERY_HEADER)).toBe('t1');
  });

  it('si la API rechaza el token, pide otro y repite una sola vez', async () => {
    const { adapter, sent } = fakeNetwork((request) =>
      AxiosHeaders.from(request.headers).get(ANTIFORGERY_HEADER) === 't1'
        ? rejected(request, 'AntiforgeryTokenInvalid')
        : undefined,
    );

    const response = await withAntiforgery(adapter)(config('post', '/contracts'));

    expect(response.data).toEqual({ done: true });
    expect(sent.map((request) => request.url)).toEqual([
      ANTIFORGERY_PATH,
      '/contracts',
      ANTIFORGERY_PATH,
      '/contracts',
    ]);
  });

  it('reconoce el rechazo aunque el cuerpo del error llegue en texto, como en la red real', async () => {
    const { adapter, sent } = fakeNetwork((request) => {
      if (AxiosHeaders.from(request.headers).get(ANTIFORGERY_HEADER) !== 't1') return undefined;
      return rejected(
        request,
        'AntiforgeryTokenInvalid',
        JSON.stringify({ code: 'AntiforgeryTokenInvalid' }),
      );
    });

    const response = await withAntiforgery(adapter)(config('post', '/accounts/me/two-factor'));

    expect(response.data).toEqual({ done: true });
    expect(sent.filter((request) => request.url === ANTIFORGERY_PATH)).toHaveLength(2);
  });

  it('un cuerpo de error que no es JSON no se repite', async () => {
    const { adapter, sent } = fakeNetwork((request) => {
      return rejected(request, 'x', '<html>Bad Request</html>');
    });

    await expect(withAntiforgery(adapter)(config('post', '/contracts'))).rejects.toBeInstanceOf(
      AxiosError,
    );
    expect(sent.filter((request) => request.url === '/contracts')).toHaveLength(1);
  });

  it('tras abrir o cerrar sesión, o crear la cuenta, pide un token nuevo, ligado al nuevo usuario', async () => {
    const { adapter, sent } = fakeNetwork();
    const network = withAntiforgery(adapter);

    await network(config('post', '/sessions'));
    await network(config('post', '/accounts/me/two-factor'));
    await network(config('delete', '/sessions/current'));
    await network(config('post', '/accounts'));
    await network(config('post', '/contracts'));

    const tokens = sent
      .filter((request) => request.url !== ANTIFORGERY_PATH)
      .map((request) => AxiosHeaders.from(request.headers).get(ANTIFORGERY_HEADER));
    expect(tokens).toEqual(['t1', 't2', 't2', 't3', 't4']);
  });

  it('otros errores no se repiten', async () => {
    const { adapter, sent } = fakeNetwork((request) => rejected(request, 'Validation'));

    await expect(withAntiforgery(adapter)(config('post', '/contracts'))).rejects.toMatchObject({
      response: { data: { code: 'Validation' } },
    });
    expect(sent.filter((request) => request.url === '/contracts')).toHaveLength(1);
  });

  it('una respuesta sin token es un error, y la próxima vez lo vuelve a pedir', async () => {
    let calls = 0;
    const adapter = vi.fn<AxiosAdapter>(async (request) => {
      calls += 1;
      if (request.url === ANTIFORGERY_PATH) return ok(request, calls === 1 ? '{}' : { token: 't' });
      return ok(request, { done: true });
    });
    const network = withAntiforgery(adapter);

    await expect(network(config('post', '/contracts'))).rejects.toThrow(/token/);
    await expect(network(config('post', '/contracts'))).resolves.toMatchObject({
      data: { done: true },
    });
  });

  it('si no se puede pedir el token, la próxima vez lo vuelve a pedir', async () => {
    let fail = true;
    const adapter = vi.fn<AxiosAdapter>(async (request) => {
      if (request.url === ANTIFORGERY_PATH && fail) {
        fail = false;
        throw new AxiosError('Network Error', 'ERR_NETWORK', request);
      }
      return ok(request, request.url === ANTIFORGERY_PATH ? { token: 't2' } : { done: true });
    });
    const network = withAntiforgery(adapter);

    await expect(network(config('post', '/contracts'))).rejects.toMatchObject({
      code: 'ERR_NETWORK',
    });
    await expect(network(config('post', '/contracts'))).resolves.toMatchObject({
      data: { done: true },
    });
  });
});
