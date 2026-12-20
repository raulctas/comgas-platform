import { Suspense } from 'react';
import { useTranslation } from 'react-i18next';
import { Outlet } from 'react-router-dom';

import { BrandLogo } from 'components/brand-logo';
import { LanguageSelector } from 'components/language-selector';
import { Spinner } from 'components/spinner';
import { useCurrentUser, useLogout } from 'queries/accounts';

import styles from './panel-layout.module.css';

/**
 * Panel de gestión (/admin): una barra propia con la marca, el idioma y, con sesión, quién
 * ha entrado y el botón para salir. Sin el menú, el buscador, los botones de compra ni el
 * pie de la web pública.
 */
export const PanelLayout = () => {
  const { t } = useTranslation();
  const user = useCurrentUser();
  const logout = useLogout();

  return (
    <div className={styles.layout}>
      <header className={styles.header}>
        <div className={styles.bar}>
          <BrandLogo tone="dark" />
          <span className={styles.label}>{t('adminPage.title')}</span>
          <div className={styles.actions}>
            <LanguageSelector tone="dark" />
            {user.data && (
              <>
                <span className={styles.user}>{user.data.fullName}</span>
                <button
                  type="button"
                  className={styles.logout}
                  onClick={() => logout.mutate()}
                  disabled={logout.isPending}
                >
                  {t('adminPage.logout')}
                </button>
              </>
            )}
          </div>
        </div>
      </header>
      <main className={styles.main}>
        <Suspense fallback={<Spinner size="lg" label={t('common.loading')} />}>
          <Outlet />
        </Suspense>
      </main>
    </div>
  );
};
