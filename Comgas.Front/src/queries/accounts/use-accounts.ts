import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';

export type UserRole = 'Customer' | 'Manager' | 'Administrator';

export interface CurrentUser {
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
  isTwoFactorEnabled: boolean;
  twoFactorSetupRequired: boolean;
  languageCode: string;
}

export interface TwoFactorSetup {
  secret: string;
  provisioningUri: string;
}

const CURRENT_USER_KEY = ['accounts', 'me'];

/** GET ~/accounts/me: null si no hay sesión (401). */
export const useCurrentUser = () =>
  useQuery({
    queryKey: CURRENT_USER_KEY,
    queryFn: async () => {
      try {
        return (await apiClient.get<CurrentUser>('/accounts/me')).data;
      } catch {
        return null;
      }
    },
    staleTime: 60_000,
  });

/** POST ~/sessions. */
export const useLogin = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: { email: string; password: string; twoFactorCode?: string }) =>
      (await apiClient.post<CurrentUser>('/sessions', input)).data,
    onSuccess: (user) => client.setQueryData(CURRENT_USER_KEY, user),
  });
};

/** DELETE ~/sessions/current. */
export const useLogout = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: () => apiClient.delete('/sessions/current'),
    onSuccess: () => client.setQueryData(CURRENT_USER_KEY, null),
  });
};

/** POST ~/accounts/me/two-factor: sin código, la clave; con código, lo activa. */
export const useConfigureTwoFactor = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (code?: string) =>
      (
        await apiClient.post<{ setup?: TwoFactorSetup; user?: CurrentUser }>(
          '/accounts/me/two-factor',
          {
            code,
          },
        )
      ).data,
    onSuccess: (result) => {
      if (result.user) {
        client.setQueryData(CURRENT_USER_KEY, result.user);
      }
    },
  });
};

/** POST ~/password-resets (204 siempre). */
export const useRequestPasswordReset = () =>
  useMutation({ mutationFn: (email: string) => apiClient.post('/password-resets', { email }) });

/** PUT ~/password-resets: crea o cambia la contraseña con el token del enlace. */
export const useResetPassword = () =>
  useMutation({
    mutationFn: (input: { email: string; token: string; password: string }) =>
      apiClient.put('/password-resets', input),
  });
