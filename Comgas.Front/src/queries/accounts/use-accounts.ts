import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';

export type UserRole = 'Customer' | 'Manager' | 'Administrator' | 'AdministrativeDirector';

export interface CurrentUser {
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
  isTwoFactorEnabled: boolean;
  twoFactorSetupRequired: boolean;
  languageCode: string;
  isEmailConfirmed: boolean;
  /** Teléfono y país del alta; los gestores no los tienen. */
  phone: string | null;
  countryId: string | null;
  /** El punto de un gestor; sin él no ve ningún pedido. */
  pickupPointId?: string | null;
}

/** El equipo: no usan la web pública, solo sus pedidos y sus datos. */
export const isStaff = (user: CurrentUser | null | undefined) =>
  user !== null && user !== undefined && user.role !== 'Customer';

export interface RegisterCustomerInput {
  email: string;
  password: string;
  fullName: string;
  phone: string | null;
  countryId: string;
  languageCode: string;
  acceptsTerms: true;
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

export type UpdateProfileInput = Pick<
  RegisterCustomerInput,
  'fullName' | 'phone' | 'countryId' | 'languageCode'
>;

/** PUT ~/accounts/me/profile: el cliente corrige sus datos. */
export const useUpdateProfile = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: UpdateProfileInput) =>
      (await apiClient.put<CurrentUser>('/accounts/me/profile', input)).data,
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

/**
 * POST ~/accounts: alta de cliente. La API abre la sesión, así que se vuelve a pedir el usuario, y se
 * espera a tenerlo. «all» porque la página de alta no lo usa: sin eso quedaría guardado que no hay
 * sesión y Mi cuenta mandaría al acceso.
 */
export const useRegisterCustomer = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (input: RegisterCustomerInput) => apiClient.post('/accounts', input),
    onSuccess: () => client.invalidateQueries({ queryKey: CURRENT_USER_KEY, refetchType: 'all' }),
  });
};

/** POST ~/accounts/email-confirmations: confirma el correo con el enlace de account.verify. */
export const useConfirmEmail = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (input: { userId: string; token: string }) =>
      apiClient.post('/accounts/email-confirmations', input),
    onSuccess: () => client.invalidateQueries({ queryKey: CURRENT_USER_KEY }),
  });
};

/** POST ~/accounts/email-confirmations/resend: nuevo enlace para la sesión actual. */
export const useResendEmailConfirmation = () =>
  useMutation({ mutationFn: () => apiClient.post('/accounts/email-confirmations/resend') });
