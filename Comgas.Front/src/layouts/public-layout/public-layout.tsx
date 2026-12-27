import { Suspense, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate, Outlet, useLocation } from 'react-router-dom';

import { Spinner } from 'components/spinner';
import { staffHome } from 'constants/account-menu';
import { isStaff, useCurrentUser } from 'queries/accounts';

import styles from './public-layout.module.css';
import { SiteFooter } from './site-footer';
import { SiteHeader } from './site-header';

const MAIN_CONTENT_ID = 'main-content';

/**
 * Estructura de la zona pública: cabecera, contenido y pie. Es para visitantes y clientes: un
 * gestor o un administrador con sesión va a su inicio.
 */
export const PublicLayout = () => {
  const { t } = useTranslation();
  const { pathname, hash } = useLocation();
  const user = useCurrentUser();

  // Cada página nueva empieza arriba, salvo que el enlace apunte a una sección (#id).
  useEffect(() => {
    const target = hash ? document.getElementById(decodeURIComponent(hash.slice(1))) : null;
    if (target) {
      target.scrollIntoView?.({ block: 'start' });
    } else {
      window.scrollTo(0, 0);
    }
  }, [pathname, hash]);

  if (user.data && isStaff(user.data)) {
    return <Navigate to={staffHome(user.data.role)} replace />;
  }

  return (
    <>
      <a href={`#${MAIN_CONTENT_ID}`} className={styles.skipLink}>
        {t('common.skipToContent')}
      </a>
      <SiteHeader />
      <main id={MAIN_CONTENT_ID} tabIndex={-1} className={styles.main}>
        {/* Las páginas se cargan bajo demanda: mientras llega una, la cabecera y el pie siguen ahí. */}
        <Suspense
          fallback={
            <div className={styles.loading}>
              <Spinner size="lg" label={t('common.loading')} />
            </div>
          }
        >
          <Outlet />
        </Suspense>
      </main>
      <SiteFooter />
    </>
  );
};
