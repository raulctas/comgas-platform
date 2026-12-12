import { useEffect, useRef } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';

import styles from './contact.module.css';

/**
 * Aviso de envío en la demostración. Recibe el foco al aparecer: en móvil el botón
 * de enviar queda lejos del principio del formulario y el aviso no se vería.
 */
export const DemoSentNotice = () => {
  const { t } = useTranslation();
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    ref.current?.focus();
  }, []);

  return (
    <div ref={ref} tabIndex={-1} className={styles.notice}>
      <Alert variant="info" title={t('contactPage.demoSentTitle')}>
        {t('contactPage.demoSentText')}
      </Alert>
    </div>
  );
};
