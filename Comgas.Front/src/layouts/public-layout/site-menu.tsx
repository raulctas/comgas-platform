import {
  BookOpen,
  CircleHelp,
  CircleUserRound,
  Cylinder,
  FileSignature,
  Info,
  LayoutGrid,
  LucideIcon,
  Mail,
  MapPin,
  MessageSquareWarning,
  RefreshCw,
  Scale,
  ShieldCheck,
  ShoppingCart,
  Wrench,
  X,
} from 'lucide-react';
import { KeyboardEvent, useEffect, useId, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, NavLink } from 'react-router-dom';

import { LanguageSelector } from 'components/language-selector';
import { MENU_SECTIONS, NavigationItem } from 'constants/navigation';
import { routes } from 'constants/routes';
import type { ProductType } from 'interfaces/catalog';
import { localized } from 'libs/format';
import { useCurrentUser } from 'queries/accounts';
import { useProducts } from 'queries/catalog';

import styles from './site-menu.module.css';

const ITEM_ICONS: Record<string, LucideIcon> = {
  allProducts: LayoutGrid,
  newCylinder: Cylinder,
  refill: RefreshCw,
  installationModule: Wrench,
  contract: FileSignature,
  buy: ShoppingCart,
  howItWorks: Info,
  pickupPoints: MapPin,
  aboutUs: BookOpen,
  contact: Mail,
  rights: Scale,
  complaints: MessageSquareWarning,
  safety: ShieldCheck,
  faq: CircleHelp,
};

const PRODUCT_ICONS: Record<ProductType, LucideIcon> = {
  newCylinder: Cylinder,
  refill: RefreshCw,
  installationModule: Wrench,
};

/** Los apartados con un solo enlace van juntos al final, para no repetir su título. */
const MENU_GROUPS = [
  ...MENU_SECTIONS.filter(({ items }) => items.length > 1).map(({ id, items }) => ({
    titleKey: `nav.sections.${id}`,
    items,
  })),
  {
    titleKey: 'nav.helpAndInformation',
    items: MENU_SECTIONS.filter(({ items }) => items.length === 1).flatMap(({ items }) => items),
  },
];

interface SiteMenuProps {
  id: string;
  onClose: () => void;
}

/**
 * Menú lateral de la web: se abre por la izquierda con la página oscurecida detrás. Arriba, el
 * saludo que lleva a la cuenta; debajo, los apartados. En móvil incluye además Contratar y el
 * idioma, que en escritorio están en la cabecera (Comprar se ve siempre).
 */
export const SiteMenu = ({ id, onClose }: SiteMenuProps) => {
  const { t, i18n } = useTranslation();
  const user = useCurrentUser();
  const { data: products } = useProducts();
  const titleId = useId();
  const drawerRef = useRef<HTMLDivElement>(null);
  const closeRef = useRef<HTMLButtonElement>(null);

  // Con el menú abierto la página de detrás no se desplaza ni salta al perder su barra.
  useEffect(() => {
    closeRef.current?.focus();
    const { body, documentElement } = document;
    const { overflow, paddingRight } = body.style;
    body.style.paddingRight = `${window.innerWidth - documentElement.clientWidth}px`;
    body.style.overflow = 'hidden';
    return () => {
      body.style.overflow = overflow;
      body.style.paddingRight = paddingRight;
    };
  }, []);

  /** El tabulador da la vuelta dentro del menú. */
  const keepFocusInside = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key !== 'Tab') {
      return;
    }
    const controls = Array.from(
      drawerRef.current?.querySelectorAll<HTMLElement>('a[href], button') ?? [],
    );
    const [first] = controls;
    const last = controls[controls.length - 1];
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first.focus();
    }
  };

  /** Los productos del menú son los que se venden ahora; mientras llegan, los de siempre. */
  const productItems = products?.map(({ slug, name, type }) => ({
    id: slug,
    to: routes.productDetail(slug),
    icon: PRODUCT_ICONS[type],
    label: localized(name, i18n.language),
  }));

  const entriesOf = (items: NavigationItem[]) => {
    const entries = items.map(({ id, to }) => ({
      id,
      to,
      icon: ITEM_ICONS[id],
      label: t(`nav.items.${id}`),
    }));
    return productItems && items[0].id === 'allProducts' ? [entries[0], ...productItems] : entries;
  };

  const renderItem = ({ id: itemId, to, icon: Icon, label }: ReturnType<typeof entriesOf>[0]) => {
    return (
      <li key={itemId}>
        <NavLink to={to} end className={styles.item} onClick={onClose}>
          <Icon aria-hidden="true" size={20} />
          {label}
        </NavLink>
      </li>
    );
  };

  return (
    <div className={styles.overlay}>
      <button
        type="button"
        className={styles.backdrop}
        aria-label={t('nav.close')}
        tabIndex={-1}
        onClick={onClose}
      />
      <div
        ref={drawerRef}
        id={id}
        className={styles.drawer}
        role="dialog"
        aria-modal="true"
        aria-label={t('nav.menu')}
        onKeyDown={keepFocusInside}
      >
        <div className={styles.top}>
          <Link
            to={user.data ? routes.account : routes.login}
            className={styles.greeting}
            onClick={onClose}
          >
            <CircleUserRound aria-hidden="true" size={26} />
            {user.data
              ? t('nav.greeting', { name: user.data.fullName.split(' ')[0] })
              : t('nav.greetingSignIn')}
          </Link>
          <button
            ref={closeRef}
            type="button"
            className={styles.close}
            aria-label={t('nav.close')}
            onClick={onClose}
          >
            <X aria-hidden="true" size={24} />
          </button>
        </div>

        <div className={styles.content}>
          <div className={styles.mobileActions}>
            <LanguageSelector />
          </div>

          <nav aria-label={t('nav.mainNavigation')}>
            {MENU_GROUPS.map(({ titleKey, items }) => (
              <section key={titleKey} className={styles.section}>
                <h2 id={`${titleId}-${titleKey}`}>{t(titleKey)}</h2>
                <ul aria-labelledby={`${titleId}-${titleKey}`}>
                  {entriesOf(items).map(renderItem)}
                </ul>
              </section>
            ))}
          </nav>
        </div>
      </div>
    </div>
  );
};
