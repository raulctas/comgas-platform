import { AxiosError, isAxiosError } from 'axios';

import type { Schemas } from './schemas';

export type ComgasErrorType = Schemas['ComgasErrorType'];

/** Respuesta de error de la API (Problem Details, RFC 9457). */
interface ProblemDetails {
  status?: number;
  title?: string;
  code?: ComgasErrorType;
  traceId?: string;
  errors?: Record<string, string[]>;
  details?: Record<string, unknown>;
}

/**
 * Error de una llamada a la API, ya interpretado. La web traduce el error por su
 * `code` y muestra el `traceId` para que el cliente lo pueda dar a soporte.
 */
export class ApiError extends Error {
  readonly status: number;
  readonly code?: ComgasErrorType;
  readonly traceId?: string;
  readonly fieldErrors: Record<string, string[]>;
  /** Datos del error para el mensaje, como el número del cilindro. */
  readonly details: Record<string, unknown>;

  constructor(status: number, problem: ProblemDetails = {}) {
    super(problem.title ?? `Error ${status}`);
    this.name = 'ApiError';
    this.status = status;
    this.code = problem.code;
    this.traceId = problem.traceId;
    this.fieldErrors = problem.errors ?? {};
    this.details = problem.details ?? {};
  }

  /** Convierte cualquier error de axios (o de red) en un ApiError. */
  static from(error: unknown): ApiError {
    if (error instanceof ApiError) return error;
    if (isAxiosError(error)) {
      const response = (error as AxiosError<ProblemDetails>).response;
      if (!response) {
        // Sin respuesta: sin conexión o el servidor no contesta.
        return new ApiError(0, { title: error.message });
      }
      const traceId = response.data?.traceId ?? response.headers?.['x-trace-id'];
      return new ApiError(response.status, { ...response.data, traceId });
    }
    return new ApiError(0, { title: error instanceof Error ? error.message : String(error) });
  }

  get isNotFound() {
    return this.status === 404;
  }

  get isNetworkError() {
    return this.status === 0;
  }
}
