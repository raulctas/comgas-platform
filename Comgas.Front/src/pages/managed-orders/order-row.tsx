import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import type { ManagedOrderSummary } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';

import styles from './managed-orders.module.css';
import { OrderStatusBadge } from './order-status-badge';

/** Un pedido en una lista del panel; lleva a su ficha. */
export const OrderRow = ({ order }: { order: ManagedOrderSummary }) => {
  const { t, i18n } = useTranslation();
  const isReady = order.status === 'ReadyForPickup';

  return (
    <Link to={routes.accountOrder(order.reservationCode)} className={styles.row}>
      <span className={styles.rowMain}>
        <span className={styles.holder}>{order.holderFullName}</span>
        <span className={styles.meta}>
          {order.reservationCode} · {order.contractNumber}
        </span>
        <span className={styles.meta}>{order.productsSummary}</span>
        <span className={styles.meta}>
          {order.holderPhone} · {order.pickupPointName}
        </span>
        {isReady && order.pickupAvailableFrom && (
          <span className={styles.meta}>
            {t('managedOrders.pickupFrom', {
              date: formatDateTime(order.pickupAvailableFrom, i18n.language),
            })}
          </span>
        )}
      </span>
      <span className={styles.rowSide}>
        {/* «Sin recoger» ya dice que está listo: sustituye a la etiqueta del estado. */}
        {isReady && order.isNotCollected ? (
          <span className={`${styles.status} ${styles.problem}`}>
            {t('managedOrders.notCollected')}
          </span>
        ) : (
          <OrderStatusBadge status={order.status} />
        )}
        <span className={styles.total}>{formatMoney(order.total, i18n.language)}</span>
        <time className={styles.meta} dateTime={order.createdAt}>
          {formatDateTime(order.createdAt, i18n.language)}
        </time>
      </span>
    </Link>
  );
};
