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
  contract: '/contract',
  contractCreated: '/contract/created',
  buy: '/buy',
  orderFind: '/orders/find',
  /** Seguimiento del pedido: /orders/{código}?t={token} (enlace de los correos y vuelta de la pasarela). */
  order: (reservationCode: string) => `/orders/${reservationCode}`,
  howItWorks: '/how-it-works',
  safety: '/safety',
  aboutUs: '/about-us',
  rights: '/rights',
  faq: '/faq',
  contact: '/contact',
  /** Formulario de quejas y sugerencias, dentro de Contacto. */
  complaints: '/contact#complaints',
  legal: '/legal',
  privacy: '/privacy',
  terms: '/terms',
  login: '/login',
  resetPassword: '/reset-password',
  /** Panel de gestión (gestores y administradores). */
  admin: '/admin',
  /** Muestra del sistema de diseño; solo existe en desarrollo. */
  designSystem: '/design-system',
} as const;
