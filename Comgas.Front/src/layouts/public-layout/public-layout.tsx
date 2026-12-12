import { Suspense, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Outlet, useLocation } from 'react-router-dom';

import { Spinner } from 'components/spinner';

import { DemoBanner } from './demo-banner';
import styles from './public-layout.module.css';
import { SiteFooter } from './site-footer';
import { SiteHeader } from './site-header';

export const MAIN_CONTENT_ID = 'main-content';

/** Estructura de la zona pública: aviso de demostración, cabecera, contenido y pie. */
export const PublicLayout = () => {
  const { t } = useTranslation();
  const { pathname, hash } = useLocation();

  // Cada página nueva empieza arriba, salvo que el enlace apunte a una sección (#id).
  useEffect(() => {
    const target = hash ? document.getElementById(decodeURIComponent(hash.slice(1))) : null;
    if (target) {
      target.scrollIntoView?.({ block: 'start' });
    } else {
      window.scrollTo(0, 0);
    }
  }, [pathname, hash]);

  return (
    <>
      <a href={`#${MAIN_CONTENT_ID}`} className={styles.skipLink}>
        {t('common.skipToContent')}
      </a>
      <DemoBanner />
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
