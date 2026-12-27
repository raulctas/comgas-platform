import { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';

import { staffHome } from 'constants/account-menu';
import { routes } from 'constants/routes';
import { useCurrentUser, type UserRole } from 'queries/accounts';

/** Solo para esos roles: sin sesión, al acceso; un cliente, a Mi cuenta; alguien del equipo con otro rol, a su inicio. */
export const StaffOnly = ({
  children,
  roles = ['Manager', 'Administrator'],
}: {
  children: ReactNode;
  roles?: UserRole[];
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
  if (!roles.includes(user.data.role)) {
    return <Navigate to={staffHome(user.data.role)} replace />;
  }
  return children;
};
