import { Check } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import type { OrderStatus } from 'interfaces/managed-orders';

import styles from './my-order.module.css';

const STEPS: OrderStatus[] = ['Placed', 'Paid', 'InWarehouse', 'ReadyForPickup', 'Delivered'];

/** El camino del pedido. Con una incidencia, cancelado o reembolsado no hay camino que mostrar. */
export const OrderProgress = ({ status }: { status: OrderStatus }) => {
  const { t } = useTranslation();
  const current = STEPS.indexOf(status);

  if (current < 0) {
    return null;
  }

  return (
    <ol className={styles.progress} aria-label={t('myOrders.progress')}>
      {STEPS.map((step, index) => {
        const isDone = index < current || status === 'Delivered';
        return (
          <li
            key={step}
            className={
              isDone ? styles.stepDone : index === current ? styles.stepCurrent : undefined
            }
            aria-current={index === current ? 'step' : undefined}
          >
            <span className={styles.dot} aria-hidden="true">
              {isDone && <Check size={14} />}
            </span>
            <span>
              {t(index === 0 && current > 0 ? 'myOrders.placed' : `orderStatus.${step}`)}
              {isDone && <span className="visually-hidden"> ({t('myOrders.stepDone')})</span>}
            </span>
          </li>
        );
      })}
    </ol>
  );
};
