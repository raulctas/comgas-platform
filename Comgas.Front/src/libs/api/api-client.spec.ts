import { InternalAxiosRequestConfig } from 'axios';

import { PRODUCTS } from 'data/products';

import { createApiClient } from './api-client';
import { ApiError } from './api-error';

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
