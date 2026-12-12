import { lazy } from 'react';
import { Route } from 'react-router-dom';

import { routes as routePaths } from 'constants/routes';
import { PublicLayout } from 'layouts/public-layout';
import { AboutUs } from 'pages/about-us';
import { Buy } from 'pages/buy';
import { Contact } from 'pages/contact';
import { Contract } from 'pages/contract';
import { ContractCreated } from 'pages/contract-created';
import { Faq } from 'pages/faq';
import { Home } from 'pages/home';
import { HowItWorks } from 'pages/how-it-works';
import { LegalNotice, PrivacyPolicy, Terms } from 'pages/legal-document';
import { NotFound } from 'pages/not-found';
import { PickupPoints } from 'pages/pickup-points';
import { ProductDetail } from 'pages/product-detail';
import { Products } from 'pages/products';
import { Rights } from 'pages/rights';
import { Safety } from 'pages/safety';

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
      <Route path={routePaths.howItWorks} element={<HowItWorks />} />
      <Route path={routePaths.safety} element={<Safety />} />
      <Route path={routePaths.aboutUs} element={<AboutUs />} />
      <Route path={routePaths.rights} element={<Rights />} />
      <Route path={routePaths.faq} element={<Faq />} />
      <Route path={routePaths.contact} element={<Contact />} />
      <Route path={routePaths.contract} element={<Contract />} />
      <Route path={routePaths.contractCreated} element={<ContractCreated />} />
      <Route path={routePaths.buy} element={<Buy />} />
      <Route path={routePaths.legal} element={<LegalNotice />} />
      <Route path={routePaths.privacy} element={<PrivacyPolicy />} />
      <Route path={routePaths.terms} element={<Terms />} />
      <Route path="*" element={<NotFound />} />
    </Route>
    {DesignSystem && <Route path={routePaths.designSystem} element={<DesignSystem />} />}
  </>
);
