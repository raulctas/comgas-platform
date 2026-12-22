import { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';

import { routes } from 'constants/routes';
import { useCurrentUser } from 'queries/accounts';

/** Solo para gestores y administradores: sin sesión, al acceso; con otro rol, a Mi cuenta. */
export const StaffOnly = ({
  children,
  administratorOnly = false,
}: {
  children: ReactNode;
  /** Un gestor va a su inicio. */
  administratorOnly?: boolean;
}) => {
  const user = useCurrentUser();

  if (user.isPending) {
    return null;
  }
  if (!user.data) {
    return <Navigate to={routes.login} replace />;
  }
  if (user.data.role === 'Customer' || user.data.twoFactorSetupRequired) {
    return <Navigate to={routes.account} replace />;
  }
  if (administratorOnly && user.data.role !== 'Administrator') {
    return <Navigate to={routes.accountDashboard} replace />;
  }
  return children;
};
