import { Suspense, useEffect } from 'react';
import { LayoutDashboard, Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { NavLink, Outlet, useLocation } from 'react-router-dom';

import { BrandLogo } from 'components/brand-logo';
import { LanguageSelector } from 'components/language-selector';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { AccountMenu } from 'layouts/account-menu';

import styles from './staff-layout.module.css';

const MAIN_CONTENT_ID = 'main-content';

/**
 * Estructura de los gestores y administradores: el resumen y los pedidos en la barra, y sus datos
 * en el menú de la cuenta, sin el menú, el
 * buscador, la compra ni el pie de la web pública.
 */
export const StaffLayout = () => {
  const { t } = useTranslation();
  const { pathname } = useLocation();
  const year = new Date().getFullYear();

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);

  return (
    <>
      <a href={`#${MAIN_CONTENT_ID}`} className={styles.skipLink}>
        {t('common.skipToContent')}
      </a>
      <header className={styles.header}>
        <div className={styles.bar}>
          <BrandLogo tone="dark" compact to={routes.accountDashboard} />
          <nav className={styles.nav} aria-label={t('staffLayout.nav')}>
            <NavLink to={routes.accountDashboard}>
              <LayoutDashboard aria-hidden="true" />
              {t('staffDashboard.nav')}
            </NavLink>
            <NavLink to={routes.accountOrders}>
              <Package aria-hidden="true" />
              {t('managedOrders.title')}
            </NavLink>
          </nav>
          <AccountMenu />
        </div>
      </header>
      <main id={MAIN_CONTENT_ID} tabIndex={-1} className={styles.main}>
        <Suspense fallback={<PageLoader label={t('common.loading')} />}>
          <Outlet />
        </Suspense>
      </main>
      <footer className={styles.footer}>
        <span>{t('footer.copyright', { year })}</span>
        <LanguageSelector />
      </footer>
    </>
  );
};
