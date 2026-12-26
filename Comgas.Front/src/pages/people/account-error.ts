import { ApiError } from 'libs/api/api-error';

const KEYS: Partial<Record<NonNullable<ApiError['code']>, string>> = {
  Duplicated: 'duplicated',
  CustomerHasPendingOrders: 'pendingOrders',
  InvitationAlreadyAccepted: 'invitationAccepted',
  NotFound: 'notFound',
  ConcurrentUpdate: 'conflict',
};

/** La explicación de un error al gestionar una cuenta. */
export const accountErrorKey = (error: unknown) => {
  const { code } = ApiError.from(error);
  return `people.errors.${(code && KEYS[code]) ?? 'generic'}`;
};
