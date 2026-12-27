import { useTranslation } from 'react-i18next';

import { type BadgeTone, Badge } from 'components/panel';
import type { OrderStatus } from 'interfaces/managed-orders';

const TONES: Record<OrderStatus, BadgeTone> = {
  Placed: 'warning',
  Paid: 'info',
  InWarehouse: 'info',
  ReadyForPickup: 'success',
  Incident: 'error',
  Delivered: 'success',
  Cancelled: 'neutral',
  Refunded: 'neutral',
};

export const OrderStatusBadge = ({ status }: { status: OrderStatus }) => {
  const { t } = useTranslation();
  return <Badge tone={TONES[status]}>{t(`orderStatus.${status}`)}</Badge>;
};
