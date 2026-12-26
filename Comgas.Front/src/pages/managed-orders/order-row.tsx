import { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import type { ManagedOrderSummary } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';

import styles from './managed-orders.module.css';
import { OrderStatusBadge } from './order-status-badge';

/** Un pedido en una lista del panel; lleva a su ficha. La acción, si hay, va debajo del enlace. */
export const OrderRow = ({ order, action }: { order: ManagedOrderSummary; action?: ReactNode }) => {
  const { t, i18n } = useTranslation();
  const isReady = order.status === 'ReadyForPickup';

  const link = (
    <Link
      to={routes.accountOrder(order.reservationCode)}
      className={action ? styles.rowLink : `${styles.rowLink} ${styles.row}`}
    >
      <span className={styles.rowMain}>
        <span className={styles.holder}>{order.holderFullName}</span>
        <span className={styles.meta}>
          {order.reservationCode} · {order.contractNumber}
        </span>
        <span className={styles.meta}>{order.productsSummary}</span>
        <span className={styles.meta}>
          {/* Con acciones, el teléfono es el botón de llamar. */}
          {t('managedOrders.collects', { name: order.pickupFullName })}
          {!action && ` · ${order.pickupPhone}`} · {order.pickupPointName}
        </span>
        {isReady && order.pickupAvailableFrom && (
          <span className={styles.meta}>
            {t('managedOrders.pickupFrom', {
              date: formatDateTime(order.pickupAvailableFrom, i18n.language),
            })}
          </span>
        )}
        {order.isDelayed && (
          <span className={styles.warning}>
            {t('managedOrders.delayedSince', {
              status: t(`orderStatus.${order.status}`),
              date: formatDateTime(order.statusSince, i18n.language),
            })}
          </span>
        )}
        {order.pendingRefund && (
          <span className={styles.warning}>
            {t('managedOrders.refund.pending', {
              amount: formatMoney(order.pendingRefund, i18n.language),
            })}
          </span>
        )}
        {order.lastContact ? (
          <span className={styles.meta}>
            {t('managedOrders.lastContact', {
              result: t(`managedOrders.contacts.results.${order.lastContact.result}`),
              date: formatDateTime(order.lastContact.occurredAt, i18n.language),
            })}
          </span>
        ) : (
          isReady &&
          order.isNotCollected && (
            <span className={styles.warning}>{t('managedOrders.notContacted')}</span>
          )
        )}
      </span>
      <span className={styles.rowSide}>
        {order.isTest && (
          <span className={`${styles.status} ${styles.test}`}>{t('managedOrders.test.badge')}</span>
        )}
        {/* «Sin recoger» y «Atascado» sustituyen a la etiqueta del estado: ya se lee en la fila. */}
        {order.isDelayed || (isReady && order.isNotCollected) ? (
          <span className={`${styles.status} ${styles.problem}`}>
            {t(order.isDelayed ? 'managedOrders.delayed' : 'managedOrders.notCollected')}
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

  return action ? (
    <div className={styles.row}>
      {link}
      <div className={styles.rowAction}>{action}</div>
    </div>
  ) : (
    link
  );
};
