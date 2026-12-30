import { ComponentType, lazy } from 'react';
import { matchPath, Navigate, Route } from 'react-router-dom';

import { routes as routePaths } from 'constants/routes';
import { AccountAreaLayout } from 'layouts/account-area-layout';
import { AccountLayout } from 'layouts/account-layout';
import { PublicLayout } from 'layouts/public-layout';
import { loadChunk } from 'libs/load-chunk';
import { Buy, ContractRedirect } from 'pages/buy';
import { Home } from 'pages/home';
import { LoadError } from 'pages/load-error';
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
  // Una sola descarga para la precarga y la página: a la segunda, Vite ya no espera al CSS.
  let loading: Promise<Module> | undefined;
  const loadOnce = () => (loading ??= loadChunk(load));
  const Page = lazy(() =>
    loadOnce().then((module) => ({ default: module[name] as ComponentType })),
  );
  return Object.assign(Page, { preload: loadOnce });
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
const Complaints = lazyPage(() => import('pages/contact'), 'Complaints');
const Login = lazyPage(() => import('pages/login'), 'Login');
const ResetPassword = lazyPage(() => import('pages/reset-password'), 'ResetPassword');
const Signup = lazyPage(() => import('pages/signup'), 'Signup');
const ConfirmEmail = lazyPage(() => import('pages/confirm-email'), 'ConfirmEmail');
const Account = lazyPage(() => import('pages/account'), 'Account');
const Customers = lazyPage(() => import('pages/customers'), 'Customers');
const Managers = lazyPage(() => import('pages/managers'), 'Managers');
const ManagedComplaints = lazyPage(() => import('pages/managed-complaints'), 'ManagedComplaints');
const SalesQuotas = lazyPage(() => import('pages/sales'), 'SalesQuotas');
const SalesStatistics = lazyPage(() => import('pages/sales'), 'SalesStatistics');
const PickupPointSales = lazyPage(() => import('pages/sales'), 'PickupPointSales');
const ManagedProducts = lazyPage(() => import('pages/managed-products'), 'ManagedProducts');
const ManagedContract = lazyPage(() => import('pages/managed-contract'), 'ManagedContract');
const ManagedMunicipalities = lazyPage(
  () => import('pages/managed-municipalities'),
  'ManagedMunicipalities',
);
const ManagedPickupPoints = lazyPage(
  () => import('pages/managed-pickup-points'),
  'ManagedPickupPoints',
);
const ManagedPickupPoint = lazyPage(
  () => import('pages/managed-pickup-points'),
  'ManagedPickupPoint',
);
const PickupContacts = lazyPage(() => import('pages/pickup-contacts'), 'PickupContacts');
const TestPayment = lazyPage(() => import('pages/test-payment'), 'TestPayment');
const MyOrders = lazyPage(() => import('pages/my-orders'), 'MyOrders');
const MyOrder = lazyPage(() => import('pages/my-orders'), 'MyOrder');
const StaffDashboard = lazyPage(() => import('pages/staff-dashboard'), 'StaffDashboard');
const ManagedOrders = lazyPage(() => import('pages/managed-orders'), 'ManagedOrders');
const ManagedOrder = lazyPage(() => import('pages/managed-orders'), 'ManagedOrder');
const DeliverOrder = lazyPage(() => import('pages/deliver-order'), 'DeliverOrder');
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
  [routePaths.complaints, Complaints],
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
  // Si falla, el error lo recibe la página al pintarse.
  entry?.[1].preload().catch(() => {});
};

/** Rutas de la web. */
export const routes = (
  <Route errorElement={<LoadError />}>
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
      <Route path={routePaths.complaints} element={<Complaints />} />
      {/* Contratar era una página aparte; ahora va dentro de la compra. */}
      <Route path="/contract/*" element={<ContractRedirect />} />
      <Route path={routePaths.buy} element={<Buy />} />
      <Route path={routePaths.legal} element={<LegalNotice />} />
      <Route path={routePaths.privacy} element={<PrivacyPolicy />} />
      <Route path={routePaths.terms} element={<Terms />} />
      <Route path="*" element={<NotFound />} />
    </Route>
    {/* Mi cuenta: dentro de la web para el cliente; aparte para gestores y administradores. */}
    <Route element={<AccountAreaLayout />}>
      <Route path={routePaths.account} element={<Account />} />
      <Route path={routePaths.accountDashboard} element={<StaffDashboard />} />
      <Route path={routePaths.accountDeliver} element={<DeliverOrder />} />
      <Route path={routePaths.accountOrders} element={<ManagedOrders />} />
      <Route path={routePaths.accountCustomers} element={<Customers />} />
      <Route path={routePaths.accountManagers} element={<Managers />} />
      <Route path={routePaths.accountComplaints} element={<ManagedComplaints />} />
      <Route path={routePaths.accountQuotas} element={<SalesQuotas />} />
      <Route path={routePaths.accountSales} element={<PickupPointSales />} />
      <Route path={routePaths.accountSalesStatistics} element={<SalesStatistics />} />
      <Route path={routePaths.accountProducts} element={<ManagedProducts />} />
      <Route
        path={routePaths.accountCustomerContract(':contractNumber')}
        element={<ManagedContract />}
      />
      <Route path={routePaths.accountMunicipalities} element={<ManagedMunicipalities />} />
      <Route path={routePaths.accountPickupPoints} element={<ManagedPickupPoints />} />
      <Route path={routePaths.accountPickupPointNew} element={<ManagedPickupPoint />} />
      <Route
        path={routePaths.accountPickupPoint(':pickupPointId')}
        element={<ManagedPickupPoint />}
      />
      <Route path={routePaths.accountContacts} element={<PickupContacts />} />
      {/* Antes, los contratos de la cuenta. */}
      <Route
        path="/account/contracts"
        element={<Navigate to={routePaths.accountContacts} replace />}
      />
      <Route path={routePaths.myOrders} element={<MyOrders />} />
      <Route path="/account/my-orders/:reservationCode" element={<MyOrder />} />
      <Route path="/account/orders/:reservationCode" element={<ManagedOrder />} />
    </Route>
    {/* Acceso: sin la cabecera ni el pie de la web pública. */}
    <Route element={<AccountLayout />}>
      <Route path={routePaths.login} element={<Login />} />
      <Route path={routePaths.resetPassword} element={<ResetPassword />} />
      <Route path={routePaths.signup} element={<Signup />} />
      <Route path={routePaths.confirmEmail} element={<ConfirmEmail />} />
      <Route path={routePaths.testPayment} element={<TestPayment />} />
    </Route>
    {/* El antiguo panel lleva a Mi cuenta. */}
    <Route path={routePaths.admin} element={<Navigate to={routePaths.account} replace />} />
    {DesignSystem && <Route path={routePaths.designSystem} element={<DesignSystem />} />}
  </Route>
);
