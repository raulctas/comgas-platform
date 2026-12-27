import { Suspense, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Outlet, useLocation } from 'react-router-dom';

import { BrandLogo } from 'components/brand-logo';
import { LanguageSelector } from 'components/language-selector';
import { PageLoader } from 'components/page-loader';
import { staffHome } from 'constants/account-menu';
import { routes } from 'constants/routes';
import { AccountMenu } from 'layouts/account-menu';
import { useCurrentUser } from 'queries/accounts';

import styles from './staff-layout.module.css';

const MAIN_CONTENT_ID = 'main-content';

/**
 * Estructura de los gestores y administradores, sin el menú, el buscador, la compra ni el pie de la
 * web pública. El logotipo lleva al inicio y el menú de la cuenta, a los pedidos y a sus datos.
 */
export const StaffLayout = () => {
  const { t } = useTranslation();
  const { pathname } = useLocation();
  const user = useCurrentUser();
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
          <BrandLogo
            tone="dark"
            to={user.data ? staffHome(user.data.role) : routes.accountDashboard}
          />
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
