import { QueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';

import { ApiError } from './api/api-error';

/** Reintenta solo los fallos de red o del servidor, nunca un 4xx (no cambiaría nada). */
const shouldRetry = (failureCount: number, error: unknown) => {
  const status = error instanceof ApiError ? error.status : 0;
  return failureCount < 2 && (status === 0 || status >= 500);
};

/** Lo que ve cualquiera y cambia poco: se puede guardar. Los puntos no: llevan lo que queda en cada uno. */
const PUBLIC_DATA = [queryKeys.catalog.all, queryKeys.coverage.all];

const MINUTE = 60_000;

/**
 * Lo demás (lo que depende de la cuenta y los cupos) no se guarda: se olvida al salir de la
 * pantalla y se pide otra vez al entrar y al volver a la pestaña. Así nadie ve datos de otra cuenta
 * ni un gestor los de un punto que ya no lleva.
 */
const createQueryClient = () => {
  const client = new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 0,
        gcTime: 0,
        retry: shouldRetry,
        refetchOnWindowFocus: 'always',
      },
      mutations: {
        retry: false,
      },
    },
  });
  PUBLIC_DATA.forEach((queryKey) =>
    client.setQueryDefaults(queryKey, {
      staleTime: MINUTE,
      gcTime: 5 * MINUTE,
      refetchOnWindowFocus: false,
    }),
  );
  // Quién tiene la sesión: lo usan todas las páginas.
  client.setQueryDefaults(queryKeys.currentUser, { staleTime: MINUTE, gcTime: Infinity });
  return client;
};

/** Cliente único de la web. */
export const queryClient = createQueryClient();
