/**
 * Mapa central de rutas (Pantallas y rutas). Toda navegación (Link, NavLink) usa
 * estas constantes, nunca textos sueltos. Las páginas llegan con sus tareas; hasta
 * entonces su ruta muestra la página 404.
 */
export const routes = {
  home: '/',
  products: '/products',
  productDetail: (slug: string) => `/products/${slug}`,
  pickupPoints: '/pickup-points',
  buy: '/buy',
  /** La compra con lo de un pedido anterior. */
  repeatOrder: (reservationCode: string) => `/buy?repeat=${reservationCode}`,
  howItWorks: '/how-it-works',
  safety: '/safety',
  aboutUs: '/about-us',
  rights: '/rights',
  faq: '/faq',
  contact: '/contact',
  /** Enviar una queja o sugerencia. */
  complaints: '/complaints',
  legal: '/legal',
  privacy: '/privacy',
  terms: '/terms',
  login: '/login',
  resetPassword: '/reset-password',
  signup: '/signup',
  confirmEmail: '/confirm-email',
  /** Antiguo panel de gestión: lleva a Mi cuenta. */
  admin: '/admin',
  /** Mi cuenta: datos del usuario y, según su rol, sus menús. */
  account: '/account',
  /** Inicio de gestores y administradores: resumen de los pedidos. */
  accountDashboard: '/account/dashboard',
  /** Pedidos del panel (gestores): pestañas abiertos (?tab=open) e historial (?tab=history). */
  accountOrders: '/account/orders',
  /** Las personas de Cuba que pueden recoger los pedidos del cliente. */
  accountContacts: '/account/contacts',
  accountOrdersHistory: '/account/orders?tab=history',
  /** Pedidos abiertos en un estado, o sin recoger (NotCollected). */
  accountOrdersByStatus: (status: string) => `/account/orders?status=${status}`,
  /** Los entregados, en el historial. */
  accountOrdersDelivered: '/account/orders?tab=history&status=Delivered',
  /** Los cancelados con dinero por devolver, en el historial. */
  accountOrdersPendingRefund: '/account/orders?tab=history&status=RefundPending',
  /** Los pedidos de un contrato, en la pestaña de los abiertos o en la del historial. */
  accountOrdersOfContract: (contractNumber: string, isOpen: boolean, pickupPointId = '') =>
    `/account/orders?${isOpen ? '' : 'tab=history&'}search=${contractNumber}${pickupPointId && `&point=${pickupPointId}`}`,
  /** Clientes: los del gestor o, para el administrador y la dirección, todos. */
  accountCustomers: '/account/customers',
  /** La ficha de un contrato (la dirección solo la consulta). */
  accountCustomerContract: (contractNumber: string) =>
    `/account/customers/contracts/${contractNumber}`,
  /** El equipo: gestores, dirección y administradores (solo administradores). */
  accountManagers: '/account/managers',
  /** Cupos de venta de cada punto (dirección y administradores). */
  accountQuotas: '/account/quotas',
  accountQuotasOfPoint: (pickupPointId: string) => `/account/quotas?point=${pickupPointId}`,
  /** Ventas por punto (dirección y administradores). */
  accountSales: '/account/sales',
  accountSalesBetween: (from: string, to: string) => `/account/sales?from=${from}&to=${to}`,
  /** Cómo evolucionan las ventas (dirección y administradores). */
  accountSalesStatistics: '/account/sales/statistics',
  accountSalesStatisticsOfPoint: (pickupPointId: string) =>
    `/account/sales/statistics?point=${pickupPointId}`,
  /** Consultas, quejas y sugerencias recibidas (gerencia comercial y administradores). */
  accountComplaints: '/account/complaints',
  /** Los pedidos de un punto: abiertos o terminados. */
  accountOrdersOfPoint: (pickupPointId: string, isOpen: boolean) =>
    `/account/orders?${isOpen ? '' : 'tab=history&'}point=${pickupPointId}`,
  /** Productos y precios (solo administradores). */
  accountProducts: '/account/products',
  /** Municipios con servicio (solo administradores). */
  accountMunicipalities: '/account/municipalities',
  /** Puntos de entrega (solo administradores). */
  accountPickupPoints: '/account/pickup-points',
  accountPickupPointNew: '/account/pickup-points/new',
  accountPickupPoint: (pickupPointId: string) => `/account/pickup-points/${pickupPointId}`,
  /** Entregar un pedido con su código de recogida; desde un pedido, con el suyo ya puesto. */
  accountDeliver: '/account/deliver',
  accountDeliverOrder: (reservationCode: string) => `/account/deliver?order=${reservationCode}`,
  accountOrder: (reservationCode: string) => `/account/orders/${reservationCode}`,
  myOrders: '/account/my-orders',
  myOrder: (reservationCode: string) => `/account/my-orders/${reservationCode}`,
  /** El pedido al volver de la pasarela, con el resultado del pago. */
  paidOrder: (reservationCode: string, result: 'ok' | 'failed') =>
    `/account/my-orders/${reservationCode}?payment=${result}`,
  /** Página de la pasarela simulada (PaymentRedirectDto.url). */
  testPayment: '/test-payment/:paymentId',
  /** Muestra del sistema de diseño; solo existe en desarrollo. */
  designSystem: '/design-system',
} as const;
