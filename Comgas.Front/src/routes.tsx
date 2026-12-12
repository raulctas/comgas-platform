import { lazy } from 'react';
import { Route } from 'react-router-dom';

import { routes as routePaths } from 'constants/routes';
import { Home } from 'pages/home';
import { NotFound } from 'pages/not-found';

/** Muestra del sistema de diseño: solo en desarrollo, y fuera de la compilación de producción. */
const DesignSystem = import.meta.env.DEV
  ? lazy(() => import('pages/design-system').then((module) => ({ default: module.DesignSystem })))
  : null;

/** Rutas de la web. La cabecera, el pie y el resto de páginas llegan con sus tareas. */
export const routes = (
  <>
    <Route path={routePaths.home} element={<Home />} />
    {DesignSystem && <Route path={routePaths.designSystem} element={<DesignSystem />} />}
    <Route path="*" element={<NotFound />} />
  </>
);
