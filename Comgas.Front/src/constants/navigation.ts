import { routes } from './routes';

/** Un enlace del menú, del pie o del buscador. Sus textos están en `nav.items.<id>`. */
export interface NavigationItem {
  id: string;
  to: string;
}

/** Un apartado del menú. Su título está en `nav.sections.<id>`. */
export interface NavigationSection {
  id: string;
  items: NavigationItem[];
}

/** Los siete apartados del menú (Definición general, Estructura de la web). */
export const MENU_SECTIONS: NavigationSection[] = [
  {
    id: 'products',
    items: [
      { id: 'allProducts', to: routes.products },
      { id: 'newCylinder', to: routes.productDetail('cilindro-nuevo-10kg') },
      { id: 'refill', to: routes.productDetail('recarga-10kg') },
      { id: 'installationModule', to: routes.productDetail('modulo-instalacion') },
    ],
  },
  {
    id: 'purchase',
    items: [
      { id: 'contract', to: routes.contract },
      { id: 'buy', to: routes.buy },
      // «Seguir mi pedido» (routes.orderFind) vuelve cuando la API esté en el servidor (fase 2).
      { id: 'howItWorks', to: routes.howItWorks },
    ],
  },
  {
    id: 'locations',
    items: [
      { id: 'pickupPoints', to: routes.pickupPoints },
      { id: 'aboutUs', to: routes.aboutUs },
      { id: 'contact', to: routes.contact },
    ],
  },
  { id: 'rights', items: [{ id: 'rights', to: routes.rights }] },
  { id: 'complaints', items: [{ id: 'complaints', to: routes.complaints }] },
  { id: 'education', items: [{ id: 'safety', to: routes.safety }] },
  { id: 'faq', items: [{ id: 'faq', to: routes.faq }] },
];

/** Textos legales, en el pie. */
export const LEGAL_SECTION: NavigationSection = {
  id: 'legal',
  items: [
    { id: 'legal', to: routes.legal },
    { id: 'privacy', to: routes.privacy },
    { id: 'terms', to: routes.terms },
  ],
};

/** Enlaces rápidos del pie. */
export const FOOTER_LINKS: NavigationItem[] = [
  { id: 'allProducts', to: routes.products },
  { id: 'pickupPoints', to: routes.pickupPoints },
  { id: 'faq', to: routes.faq },
  { id: 'contact', to: routes.contact },
];

/** Lo que encuentra el buscador: cada enlace del menú y los textos legales, con su apartado. */
export const SEARCH_ENTRIES = [...MENU_SECTIONS, LEGAL_SECTION].flatMap((section) =>
  section.items.map((item) => ({ ...item, sectionId: section.id })),
);

/** Sugerencias del buscador antes de escribir. */
export const SEARCH_SUGGESTIONS = ['allProducts', 'pickupPoints', 'buy', 'faq'];
