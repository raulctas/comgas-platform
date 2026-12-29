import { focusManager, QueryClientProvider } from '@tanstack/react-query';
import { act, renderHook, waitFor } from '@testing-library/react';
import type { ReactNode } from 'react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { queryClient } from 'libs/query-client';
import { loadPurchase, savePurchase } from 'libs/purchase-storage';
import { useOrderPickupPoints } from 'queries/managed-orders';

import { useCurrentUser, useLogin, useLogout } from './use-accounts';

const wrapper = ({ children }: { children: ReactNode }) => (
  <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
);

const pointsOf = (user: string) => (user === 'admin' ? ['Boyeros', 'Cienfuegos'] : managerPoints);

/** Quien tiene la sesión en la API. */
let session: string | null;
let isOffline: boolean;
/** Los puntos del gestor, que puede cambiar un administrador. */
let managerPoints: string[];

const seenPoints = async (count: number) => {
  const { result, unmount } = renderHook(() => useOrderPickupPoints(), { wrapper });
  // Ni un momento con los de la otra cuenta.
  const first = result.current.data;
  await waitFor(() => expect(result.current.data).toHaveLength(count));
  unmount();
  return first;
};

describe('al cambiar de cuenta en la misma pestaña', () => {
  beforeEach(() => {
    session = 'admin';
    isOffline = false;
    managerPoints = ['Boyeros'];
    queryClient.clear();
    vi.spyOn(apiClient, 'get').mockImplementation((url: string) =>
      session === null || isOffline
        ? Promise.reject(new ApiError(isOffline ? 0 : 401))
        : (Promise.resolve({
            data:
              url === '/accounts/me'
                ? { userId: session, pickupPointIds: session === 'admin' ? [] : managerPoints }
                : pointsOf(session),
          }) as never),
    );
    vi.spyOn(apiClient, 'delete').mockImplementation(() => {
      session = null;
      return Promise.resolve({}) as never;
    });
    vi.spyOn(apiClient, 'post').mockImplementation(() => {
      session = 'manager';
      return Promise.resolve({ data: { userId: session } }) as never;
    });
  });

  afterEach(() => {
    focusManager.setFocused(undefined);
    vi.restoreAllMocks();
    queryClient.clear();
  });

  it('un gestor no ve lo que cargó la cuenta anterior', async () => {
    await seenPoints(2);
    const { result } = renderHook(
      () => ({ user: useCurrentUser(), logout: useLogout(), login: useLogin() }),
      { wrapper },
    );
    await waitFor(() => expect(result.current.user.data?.userId).toBe('admin'));

    await act(() => result.current.logout.mutateAsync());
    await waitFor(() => expect(result.current.user.data).toBeNull());

    await act(() => result.current.login.mutateAsync({ email: 'a@b.c', password: 'x' }));
    await waitFor(() => expect(result.current.user.data?.userId).toBe('manager'));
    expect(await seenPoints(1)).toBeUndefined();
  });

  it('al entrar sin haber salido, tampoco', async () => {
    await seenPoints(2);
    const { result } = renderHook(() => useLogin(), { wrapper });
    await act(() => result.current.mutateAsync({ email: 'a@b.c', password: 'x' }));
    expect(await seenPoints(1)).toBeUndefined();
  });

  /** Lo que hay en pantalla: el usuario y los puntos. */
  const openScreen = async (count: number) => {
    const { result } = renderHook(
      () => ({ user: useCurrentUser(), points: useOrderPickupPoints() }),
      { wrapper },
    );
    await waitFor(() => expect(result.current.points.data).toHaveLength(count));
    await waitFor(() => expect(result.current.user.data).toBeTruthy());
    return result;
  };

  const returnToTab = () =>
    act(async () => {
      focusManager.setFocused(false);
      focusManager.setFocused(true);
      await Promise.resolve();
    });

  it('si entra otra cuenta en otra pestaña, la pantalla abierta cambia al volver a ella', async () => {
    const screen = await openScreen(2);
    session = 'manager';
    await returnToTab();
    await waitFor(() => expect(screen.current.user.data?.userId).toBe('manager'));
    await waitFor(() => expect(screen.current.points.data).toEqual(['Boyeros']));
  });

  it('un gestor deja de ver el punto que le quitan y ve el que le ponen', async () => {
    session = 'manager';
    managerPoints = ['Boyeros', 'Cienfuegos'];
    const screen = await openScreen(2);

    managerPoints = ['Cienfuegos'];
    await returnToTab();
    await waitFor(() => expect(screen.current.points.data).toEqual(['Cienfuegos']));

    managerPoints = ['Cienfuegos', 'Cruces', 'Playa'];
    await returnToTab();
    await waitFor(() => expect(screen.current.points.data).toHaveLength(3));
  });

  it('nada de la cuenta queda guardado al salir de la pantalla', async () => {
    await seenPoints(2);
    await waitFor(() => expect(queryClient.getQueryCache().getAll()).toHaveLength(0));
  });

  it('al caducar la sesión se borra todo; un corte de red no la cierra', async () => {
    const screen = await openScreen(2);
    isOffline = true;
    await act(() => screen.current.user.refetch());
    expect(screen.current.user.data?.userId).toBe('admin');

    isOffline = false;
    session = null;
    await act(() => screen.current.user.refetch());
    await waitFor(() => expect(screen.current.user.data).toBeNull());
    expect(screen.current.points.data).toBeUndefined();
  });

  it('al salir se olvida la compra empezada', async () => {
    savePurchase({ lines: { a: 1 }, contactId: 'c-1' });
    const { result } = renderHook(() => useLogout(), { wrapper });
    await act(() => result.current.mutateAsync());
    expect(loadPurchase()).toBeNull();
  });
});
