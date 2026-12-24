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

import { ButtonLink } from 'components/button';
import { LanguageSelector } from 'components/language-selector';
import { MENU_SECTIONS, NavigationItem } from 'constants/navigation';
import { routes } from 'constants/routes';
import { useCurrentUser } from 'queries/accounts';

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
  const { t } = useTranslation();
  const user = useCurrentUser();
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

  const renderItem = (item: NavigationItem) => {
    const Icon = ITEM_ICONS[item.id];
    return (
      <li key={item.id}>
        <NavLink to={item.to} end className={styles.item} onClick={onClose}>
          <Icon aria-hidden="true" size={20} />
          {t(`nav.items.${item.id}`)}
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
            <ButtonLink to={routes.contract} variant="outline" fullWidth onClick={onClose}>
              {t('nav.contract')}
            </ButtonLink>
            <LanguageSelector />
          </div>

          <nav aria-label={t('nav.mainNavigation')}>
            {MENU_GROUPS.map(({ titleKey, items }) => (
              <section key={titleKey} className={styles.section}>
                <h2 id={`${titleId}-${titleKey}`}>{t(titleKey)}</h2>
                <ul aria-labelledby={`${titleId}-${titleKey}`}>{items.map(renderItem)}</ul>
              </section>
            ))}
          </nav>
        </div>
      </div>
    </div>
  );
};
