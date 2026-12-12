import { QueryClient } from '@tanstack/react-query';

import { ApiError } from './api/api-error';

/** Reintenta solo los fallos de red o del servidor, nunca un 4xx (no cambiaría nada). */
const shouldRetry = (failureCount: number, error: unknown) => {
  const status = error instanceof ApiError ? error.status : 0;
  return failureCount < 2 && (status === 0 || status >= 500);
};

export const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 60_000,
        retry: shouldRetry,
        refetchOnWindowFocus: false,
      },
      mutations: {
        retry: false,
      },
    },
  });

/** Cliente único de la web. */
export const queryClient = createQueryClient();
