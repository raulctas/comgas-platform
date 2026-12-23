import { InternalAxiosRequestConfig } from 'axios';

import { PRODUCTS } from 'data/products';

import { createApiClient } from './api-client';
import { ApiError } from './api-error';
import { createHybridAdapter, isLiveRoute } from './mock/mock-adapter';

describe('apiClient en modo simulado', () => {
  const client = createApiClient({ mode: 'mock', baseURL: '/api', getLanguage: () => 'en' });

  it('responde con los datos simulados sin salir a la red', async () => {
    const { data, status } = await client.get('/products');

    expect(status).toBe(200);
    expect(data).toEqual(PRODUCTS);
  });

  it('envía el idioma activo en Accept-Language y las cookies', async () => {
    let sent: InternalAxiosRequestConfig | undefined;
    client.interceptors.request.use((config) => {
      sent = config;
      return config;
    });

    await client.get('/products');

    expect(sent?.headers.get('Accept-Language')).toBe('en');
    expect(sent?.withCredentials).toBe(true);
  });

  it('una ruta que no existe es un ApiError 404 con traceId', async () => {
    const error = await client.get('/no-existe').catch((caught: unknown) => caught);

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: 404, traceId: 'mock-trace-id', isNotFound: true });
  });

  it('respeta las reglas del contrato: puntos sin provincia ni municipio → 400 Validation', async () => {
    const error = await client.get('/pickup-points').catch((caught: unknown) => caught);

    expect(error).toMatchObject({ status: 400, code: 'Validation' });
  });

  it('un servicio inexistente → 404 NotFound', async () => {
    const error = await client.get('/products/no-existe').catch((caught: unknown) => caught);

    expect(error).toMatchObject({ status: 404, code: 'NotFound' });
  });
});

describe('apiClient en modo api (fase 2)', () => {
  it('lleva a la red solo las rutas que ya sirve la API', async () => {
    const network = vi.fn(async (config: InternalAxiosRequestConfig) => ({
      data: [{ slug: 'desde-la-api' }],
      status: 200,
      statusText: 'OK',
      headers: {},
      config,
    }));
    const adapter = createHybridAdapter(network);
    const client = createApiClient({ mode: 'mock', baseURL: '/api', getLanguage: () => 'es' });
    client.defaults.adapter = adapter;

    const products = await client.get('/products');
    // Las quejas aún no están en la API: siguen simuladas.
    const complaint = await client.get('/complaints').catch((error: unknown) => error);

    expect(products.data).toEqual([{ slug: 'desde-la-api' }]);
    expect(network).toHaveBeenCalledTimes(1);
    expect(complaint).toBeDefined();
  });

  it('reconoce las rutas del catálogo, del contrato y de la compra', () => {
    const live = (method: string, url: string) =>
      isLiveRoute({ method, url, baseURL: '/api' } as InternalAxiosRequestConfig);

    expect(live('POST', '/management/orders/ABCDEFGHJK/contact-attempts')).toBe(true);
    expect(live('get', '/products')).toBe(true);
    expect(live('get', '/products/recarga-10kg')).toBe(true);
    expect(live('get', '/provinces')).toBe(true);
    expect(live('get', '/provinces/0193e2c0-0000-7000-8000-000000000006/municipalities')).toBe(
      true,
    );
    expect(live('get', '/pickup-points?provinceId=1')).toBe(true);
    expect(live('post', '/products')).toBe(false);
    expect(live('get', '/contracts/C-0001/purchase-options')).toBe(true);
    expect(live('post', '/orders')).toBe(true);
    expect(live('get', '/orders')).toBe(true);
    expect(live('get', '/orders/ABCDEFGHJK')).toBe(true);
    expect(live('post', '/complaints')).toBe(false);
  });

  it('crea el cliente con el adaptador híbrido', () => {
    const client = createApiClient({ mode: 'api', baseURL: '/api' });

    expect(typeof client.defaults.adapter).toBe('function');
  });
});
