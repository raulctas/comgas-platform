import { useTranslation } from 'react-i18next';

import type { OrderStatus } from 'interfaces/managed-orders';

import styles from './managed-orders.module.css';

const TONE: Record<OrderStatus, string> = {
  Placed: styles.pending,
  Paid: styles.active,
  InWarehouse: styles.active,
  ReadyForPickup: styles.ready,
  Incident: styles.problem,
  Delivered: styles.done,
  Cancelled: styles.closed,
  Refunded: styles.closed,
};

export const OrderStatusBadge = ({ status }: { status: OrderStatus }) => {
  const { t } = useTranslation();
  return <span className={`${styles.status} ${TONE[status]}`}>{t(`orderStatus.${status}`)}</span>;
};
