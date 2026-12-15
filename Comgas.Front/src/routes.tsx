import { ComponentType, lazy } from 'react';
import { matchPath, Route } from 'react-router-dom';

import { routes as routePaths } from 'constants/routes';
import { PublicLayout } from 'layouts/public-layout';
import { Buy } from 'pages/buy';
import { Home } from 'pages/home';
import { NotFound } from 'pages/not-found';

/**
 * Página cargada bajo demanda (F1-15): la portada, la 404 y la cabecera de la compra
 * van en el paquete principal; el resto se descarga al entrar en ella, así Inicio no
 * carga el código de formularios, compra ni textos legales.
 */
const lazyPage = <Module extends Record<string, unknown>>(
  load: () => Promise<Module>,
  name: keyof Module,
) => {
  const Page = lazy(() => load().then((module) => ({ default: module[name] as ComponentType })));
  return Object.assign(Page, { preload: load });
};

const Products = lazyPage(() => import('pages/products'), 'Products');
const ProductDetail = lazyPage(() => import('pages/product-detail'), 'ProductDetail');
const PickupPoints = lazyPage(() => import('pages/pickup-points'), 'PickupPoints');
const HowItWorks = lazyPage(() => import('pages/how-it-works'), 'HowItWorks');
const Safety = lazyPage(() => import('pages/safety'), 'Safety');
const AboutUs = lazyPage(() => import('pages/about-us'), 'AboutUs');
const Rights = lazyPage(() => import('pages/rights'), 'Rights');
const Faq = lazyPage(() => import('pages/faq'), 'Faq');
const Contact = lazyPage(() => import('pages/contact'), 'Contact');
const Contract = lazyPage(() => import('pages/contract'), 'Contract');
const ContractCreated = lazyPage(() => import('pages/contract-created'), 'ContractCreated');
const Order = lazyPage(() => import('pages/order'), 'Order');
const OrderFind = lazyPage(() => import('pages/order-find'), 'OrderFind');
const Login = lazyPage(() => import('pages/login'), 'Login');
const ResetPassword = lazyPage(() => import('pages/reset-password'), 'ResetPassword');
const Admin = lazyPage(() => import('pages/admin'), 'Admin');
const LegalNotice = lazyPage(() => import('pages/legal-document'), 'LegalNotice');
const PrivacyPolicy = lazyPage(() => import('pages/legal-document'), 'PrivacyPolicy');
const Terms = lazyPage(() => import('pages/legal-document'), 'Terms');

/** Muestra del sistema de diseño: solo en desarrollo, y fuera de la compilación de producción. */
const DesignSystem = import.meta.env.DEV
  ? lazyPage(() => import('pages/design-system'), 'DesignSystem')
  : null;

/**
 * Páginas bajo demanda por ruta, para pedirlas antes de tiempo. La compra no está:
 * su cabecera va en el paquete principal y el flujo puede esperar a que se pinte.
 */
const LAZY_PAGES: [string, { preload: () => Promise<unknown> }][] = [
  [routePaths.products, Products],
  [routePaths.productDetail(':slug'), ProductDetail],
  [routePaths.pickupPoints, PickupPoints],
  [routePaths.howItWorks, HowItWorks],
  [routePaths.safety, Safety],
  [routePaths.aboutUs, AboutUs],
  [routePaths.rights, Rights],
  [routePaths.faq, Faq],
  [routePaths.contact, Contact],
  [routePaths.contract, Contract],
  [routePaths.contractCreated, ContractCreated],
  [routePaths.order(':reservationCode'), Order],
  [routePaths.legal, LegalNotice],
  [routePaths.privacy, PrivacyPolicy],
  [routePaths.terms, Terms],
];

/**
 * Pide el código de la página de entrada al arrancar, a la vez que los textos, en
 * lugar de esperar a que estos lleguen para empezar a descargarlo.
 */
export const preloadPage = (pathname: string) => {
  const entry = LAZY_PAGES.find(([path]) => matchPath(path, pathname));
  void entry?.[1].preload();
};

/** Rutas de la web. */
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
      <Route path={routePaths.orderFind} element={<OrderFind />} />
      <Route path={routePaths.login} element={<Login />} />
      <Route path={routePaths.resetPassword} element={<ResetPassword />} />
      <Route path={routePaths.admin} element={<Admin />} />
      <Route path={routePaths.order(':reservationCode')} element={<Order />} />
      <Route path={routePaths.legal} element={<LegalNotice />} />
      <Route path={routePaths.privacy} element={<PrivacyPolicy />} />
      <Route path={routePaths.terms} element={<Terms />} />
      <Route path="*" element={<NotFound />} />
    </Route>
    {DesignSystem && <Route path={routePaths.designSystem} element={<DesignSystem />} />}
  </>
);
