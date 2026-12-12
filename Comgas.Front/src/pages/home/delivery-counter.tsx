import { useTranslation } from 'react-i18next';

import { useDeliveryStatistics } from 'queries/statistics';

import styles from './home.module.css';

/**
 * Prueba social: cilindros entregados, leídos de los pedidos entregados. No se
 * muestra mientras no haya entregas reales (nunca una cifra inventada).
 */
export const DeliveryCounter = () => {
  const { t, i18n } = useTranslation();
  const { data } = useDeliveryStatistics();

  if (!data || data.total <= 0) {
    return null;
  }

  const format = new Intl.NumberFormat(i18n.language);
  return (
    <section className={styles.counter} aria-label={t('home.counter.label')}>
      <p className={styles.counterValue}>{format.format(data.total)}</p>
      <p>{t('home.counter.total', { count: data.total })}</p>
      {data.lastWeek > 0 && (
        <p className={styles.counterNote}>
          {t('home.counter.lastWeek', {
            count: data.lastWeek,
            value: format.format(data.lastWeek),
          })}
        </p>
      )}
    </section>
  );
};
