import { CloudOff } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button, ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';

import styles from './load-error.module.css';

/**
 * Lo que se ve si una página no se puede descargar o falla al pintarse, en lugar del
 * aviso técnico de React Router. Las dos salidas cargan la web de nuevo.
 */
export const LoadError = () => {
  const { t } = useTranslation();
  usePageTitle(t('loadError.title'));

  return (
    <main className={styles.loadError}>
      <CloudOff aria-hidden="true" size={48} className={styles.icon} />
      <h1>{t('loadError.title')}</h1>
      <p className={styles.text}>{t('loadError.text')}</p>
      <div className={styles.actions}>
        <Button size="lg" onClick={() => window.location.reload()}>
          {t('common.retry')}
        </Button>
        <ButtonLink to={routes.home} reloadDocument variant="outline" size="lg">
          {t('common.homeLink')}
        </ButtonLink>
      </div>
    </main>
  );
};
