import { Suspense } from 'react';
import { useTranslation } from 'react-i18next';
import { NavLink, Outlet } from 'react-router-dom';

import { AccountMenu } from 'layouts/account-menu';
import { BrandLogo } from 'components/brand-logo';
import { LanguageSelector } from 'components/language-selector';
import { Spinner } from 'components/spinner';
import { accountNavItems } from 'constants/account-nav';
import { useCurrentUser } from 'queries/accounts';

import styles from './panel-layout.module.css';

/**
 * Mi cuenta (/account): una barra propia con la marca, el idioma y el icono de la cuenta y,
 * si el rol tiene más de un menú, una fila con ellos. Sin el menú, el buscador, los botones
 * de compra ni el pie de la web pública.
 */
export const PanelLayout = () => {
  const { t } = useTranslation();
  const user = useCurrentUser();
  const items = user.data ? accountNavItems(user.data.role) : [];

  return (
    <div className={styles.layout}>
      <header className={styles.header}>
        <div className={styles.bar}>
          <BrandLogo tone="dark" />
          <span className={styles.label}>{t('accountArea.title')}</span>
          <div className={styles.actions}>
            <LanguageSelector tone="dark" />
            <AccountMenu tone="dark" />
          </div>
        </div>
      </header>
      {items.length > 1 && (
        <nav className={styles.nav} aria-label={t('accountArea.title')}>
          <ul>
            {items.map((item) => (
              <li key={item.to}>
                <NavLink
                  to={item.to}
                  end
                  className={({ isActive }) => (isActive ? styles.current : '')}
                >
                  {t(`accountArea.nav.${item.labelKey}`)}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>
      )}
      <main className={styles.main}>
        <Suspense fallback={<Spinner size="lg" label={t('common.loading')} />}>
          <Outlet />
        </Suspense>
      </main>
    </div>
  );
};
