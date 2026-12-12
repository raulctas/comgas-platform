import { AxiosError, AxiosHeaders, AxiosResponse, InternalAxiosRequestConfig } from 'axios';

import { ApiError } from './api-error';

const config = { headers: new AxiosHeaders() } as InternalAxiosRequestConfig;

const axiosError = (response?: Partial<AxiosResponse>) =>
  new AxiosError('fallo', 'ERR', config, undefined, response as AxiosResponse | undefined);

describe('ApiError.from', () => {
  it('lee Problem Details: estado, código, traceId y errores por campo', () => {
    const error = ApiError.from(
      axiosError({
        status: 400,
        headers: {},
        data: {
          status: 400,
          code: 'InvalidNationalId',
          traceId: 'abc123',
          errors: { nationalId: ['11 dígitos'] },
        },
      }),
    );

    expect(error).toMatchObject({ status: 400, code: 'InvalidNationalId', traceId: 'abc123' });
    expect(error.fieldErrors).toEqual({ nationalId: ['11 dígitos'] });
  });

  it('toma el traceId de la cabecera X-Trace-Id si el cuerpo no lo trae', () => {
    const error = ApiError.from(
      axiosError({ status: 500, headers: { 'x-trace-id': 'xyz' }, data: '' }),
    );

    expect(error).toMatchObject({ status: 500, traceId: 'xyz' });
  });

  it('sin respuesta es un error de red (estado 0)', () => {
    const error = ApiError.from(axiosError());

    expect(error.isNetworkError).toBe(true);
  });

  it('deja pasar un ApiError tal cual', () => {
    const original = new ApiError(409);

    expect(ApiError.from(original)).toBe(original);
  });
});
