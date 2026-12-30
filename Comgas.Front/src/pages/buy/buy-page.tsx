import { lazy, Suspense } from 'react';
import { useTranslation } from 'react-i18next';

import { Breadcrumbs } from 'components/breadcrumbs';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { loadChunk } from 'libs/load-chunk';

import styles from './buy.module.css';
import { loadBuyFlow } from './load-buy-flow';

const BuyFlow = lazy(() => loadChunk(loadBuyFlow).then((module) => ({ default: module.BuyFlow })));

/**
 * Comprar (Pantallas y rutas, Comprar). El título y la
 * entradilla van en el paquete principal y se pintan enseguida; los pasos llegan
 * después (F1-15: Lighthouse en móvil de 90 o más).
 */
export const Buy = () => {
  const { t } = useTranslation();
  usePageTitle(t('buyPage.title'));

  return (
    <div className={styles.page}>
      <Breadcrumbs
        items={[{ label: t('common.home'), to: routes.home }, { label: t('buyPage.title') }]}
      />
      <header className={styles.header}>
        <h1>{t('buyPage.title')}</h1>
        <p className={styles.lead}>{t('buyPage.lead')}</p>
      </header>
      <Suspense
        fallback={
          <div className={styles.flowLoading}>
            <Spinner label={t('common.loading')} />
          </div>
        }
      >
        <BuyFlow />
      </Suspense>
    </div>
  );
};
