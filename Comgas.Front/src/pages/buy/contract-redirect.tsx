import { Navigate, useLocation } from 'react-router-dom';

import { routes } from 'constants/routes';

/** Los enlaces antiguos a contratar llegan a la compra, con el servicio que llevaran (?product=). */
export const ContractRedirect = () => (
  <Navigate to={{ pathname: routes.buy, search: useLocation().search }} replace />
);
