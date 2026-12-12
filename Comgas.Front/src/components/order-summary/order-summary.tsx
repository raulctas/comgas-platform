import { useTranslation } from 'react-i18next';

import type { Money } from 'interfaces/catalog';
import { formatMoney } from 'libs/format';

import styles from './order-summary.module.css';

export interface OrderSummaryLine {
  id: string;
  name: string;
  quantity: number;
  unitPrice: Money;
}

interface OrderSummaryProps {
  lines: OrderSummaryLine[];
  /** Nombre del punto elegido, si ya hay uno. */
  pickupPointName?: string;
}

/** Caja de resumen de la compra: líneas, total orientativo y punto de recogida. */
export const OrderSummary = ({ lines, pickupPointName }: OrderSummaryProps) => {
  const { t, i18n } = useTranslation();
  const currency = lines[0]?.unitPrice.currency ?? 'USD';
  const total = lines.reduce(
    (sum, { quantity, unitPrice }) => sum + quantity * unitPrice.amount,
    0,
  );

  return (
    <div className={styles.summary}>
      {lines.length === 0 ? (
        <p className={styles.empty}>{t('orderSummary.empty')}</p>
      ) : (
        <ul className={styles.lines}>
          {lines.map(({ id, name, quantity, unitPrice }) => (
            <li key={id}>
              <span>
                {name} <span className={styles.quantity}>× {quantity}</span>
              </span>
              <span>
                {formatMoney({ amount: quantity * unitPrice.amount, currency }, i18n.language)}
              </span>
            </li>
          ))}
        </ul>
      )}
      <p className={styles.total}>
        <span>{t('orderSummary.total')}</span>
        <span>{formatMoney({ amount: total, currency }, i18n.language)}</span>
      </p>
      <p className={styles.note}>{t('orderSummary.indicative')}</p>
      {pickupPointName && (
        <p className={styles.pickup}>{t('orderSummary.pickup', { name: pickupPointName })}</p>
      )}
    </div>
  );
};
