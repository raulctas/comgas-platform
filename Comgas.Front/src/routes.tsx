import { Route } from 'react-router-dom';

import { routes as routePaths } from 'constants/routes';
import { Home } from 'pages/home';
import { NotFound } from 'pages/not-found';

/** Rutas de la web. La cabecera, el pie y el resto de páginas llegan con sus tareas. */
export const routes = (
  <>
    <Route path={routePaths.home} element={<Home />} />
    <Route path="*" element={<NotFound />} />
  </>
);
