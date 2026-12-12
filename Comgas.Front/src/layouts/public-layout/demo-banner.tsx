import { Info } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import styles from './demo-banner.module.css';

/** Aviso de versión de demostración, en todas las páginas mientras dure la fase 1. */
export const DemoBanner = () => {
  const { t } = useTranslation();

  return (
    <div className={styles.banner} role="note" aria-label={t('demo.label')}>
      <Info aria-hidden="true" size={18} className={styles.icon} />
      <p>
        <strong>{t('demo.label')}.</strong> {t('demo.text')}
      </p>
    </div>
  );
};
