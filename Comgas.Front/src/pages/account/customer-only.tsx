import { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router-dom';

import { routes } from 'constants/routes';
import { withNext } from 'libs/next-path';
import { useCurrentUser } from 'queries/accounts';

/** Solo para clientes: sin sesión, al acceso, y de vuelta aquí; con otro rol, a Mi cuenta. */
export const CustomerOnly = ({ children }: { children: ReactNode }) => {
  const { pathname, search } = useLocation();
  const user = useCurrentUser();

  if (user.isPending) {
    return null;
  }
  if (!user.data) {
    return <Navigate to={withNext(routes.login, `${pathname}${search}`)} replace />;
  }
  if (user.data.role !== 'Customer') {
    return <Navigate to={routes.account} replace />;
  }
  return children;
};
