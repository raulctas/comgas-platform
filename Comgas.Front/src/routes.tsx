import { lazy } from 'react';
import { Route } from 'react-router-dom';

import { routes as routePaths } from 'constants/routes';
import { PublicLayout } from 'layouts/public-layout';
import { Home } from 'pages/home';
import { NotFound } from 'pages/not-found';
import { PickupPoints } from 'pages/pickup-points';
import { ProductDetail } from 'pages/product-detail';
import { Products } from 'pages/products';

/** Muestra del sistema de diseño: solo en desarrollo, y fuera de la compilación de producción. */
const DesignSystem = import.meta.env.DEV
  ? lazy(() => import('pages/design-system').then((module) => ({ default: module.DesignSystem })))
  : null;

/** Rutas de la web. El resto de páginas públicas llegan con sus tareas. */
export const routes = (
  <>
    <Route element={<PublicLayout />}>
      <Route path={routePaths.home} element={<Home />} />
      <Route path={routePaths.products} element={<Products />} />
      <Route path={routePaths.productDetail(':slug')} element={<ProductDetail />} />
      <Route path={routePaths.pickupPoints} element={<PickupPoints />} />
      <Route path="*" element={<NotFound />} />
    </Route>
    {DesignSystem && <Route path={routePaths.designSystem} element={<DesignSystem />} />}
  </>
);
