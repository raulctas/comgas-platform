import { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';

import { routes } from 'constants/routes';
import { useCurrentUser } from 'queries/accounts';

/** Solo para clientes: sin sesión, al acceso; con otro rol, a Mi cuenta. */
export const CustomerOnly = ({ children }: { children: ReactNode }) => {
  const user = useCurrentUser();

  if (user.isPending) {
    return null;
  }
  if (!user.data) {
    return <Navigate to={routes.login} replace />;
  }
  if (user.data.role !== 'Customer') {
    return <Navigate to={routes.account} replace />;
  }
  return children;
};
