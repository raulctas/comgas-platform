import { Suspense } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, Outlet } from 'react-router-dom';

import { BrandLogo } from 'components/brand-logo';
import { LanguageSelector } from 'components/language-selector';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';

import styles from './account-layout.module.css';

/**
 * Páginas de acceso (/login y /reset-password): una tarjeta centrada, sin la cabecera ni
 * el pie de la web pública, cuyos menús y botones de compra no pintan nada aquí. Solo la
 * marca, el idioma, la vuelta a la web y los textos legales.
 */
export const AccountLayout = () => {
  const { t } = useTranslation();
  const year = new Date().getFullYear();

  return (
    <div className={styles.layout}>
      <header className={styles.header}>
        <BrandLogo />
        <LanguageSelector />
      </header>
      <main className={styles.main}>
        <div className={styles.card}>
          <Suspense fallback={<Spinner size="lg" label={t('common.loading')} />}>
            <Outlet />
          </Suspense>
        </div>
        <Link to={routes.home} className={styles.back}>
          <span aria-hidden="true">←</span> {t('accountLayout.backToSite')}
        </Link>
      </main>
      <footer className={styles.footer}>
        <span>{t('footer.copyright', { year })}</span>
        <Link to={routes.privacy}>{t('nav.items.privacy')}</Link>
        <Link to={routes.terms}>{t('nav.items.terms')}</Link>
      </footer>
    </div>
  );
};
