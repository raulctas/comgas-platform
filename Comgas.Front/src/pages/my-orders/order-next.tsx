import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert, AlertVariant } from 'components/alert';
import { routes } from 'constants/routes';
import { formatDateTime, formatMoney } from 'libs/format';
import type { CustomerOrder } from 'queries/customer-orders';

/** Qué toca ahora, según el estado: la clave del texto, su tono y la fecha que lleva. */
const nextOf = (order: CustomerOrder): [string, AlertVariant, string | null] => {
  switch (order.status) {
    case 'Placed':
      return order.canPay && order.paymentDueAt
        ? ['placedPay', 'warning', order.paymentDueAt]
        : ['placed', 'warning', null];
    case 'Paid':
    case 'InWarehouse':
      return order.pickupAvailableFrom
        ? ['preparingFrom', 'info', order.pickupAvailableFrom]
        : ['preparing', 'info', null];
    case 'ReadyForPickup':
      if (order.isNotCollected) {
        return ['notCollected', 'warning', null];
      }
      return order.pickupAvailableFrom && new Date(order.pickupAvailableFrom) > new Date()
        ? ['readyFrom', 'success', order.pickupAvailableFrom]
        : ['ready', 'success', null];
    case 'Incident':
      return ['incident', 'warning', null];
    case 'Delivered':
      return ['delivered', 'success', order.deliveredAt];
    case 'Cancelled':
      return [order.refundable.amount > 0 ? 'cancelledRefund' : 'cancelled', 'info', null];
    case 'Refunded':
      return ['refunded', 'info', null];
  }
};

/** Lo primero que necesita saber un cliente de su pedido: en qué punto está y qué tiene que hacer. */
export const OrderNext = ({ order }: { order: CustomerOrder }) => {
  const { t, i18n } = useTranslation();
  const [key, variant, date] = nextOf(order);
  const needsHelp = key === 'incident' || key === 'notCollected';

  return (
    <Alert variant={variant} title={t(`orderNext.${key}.title`)}>
      {t(`orderNext.${key}.text`, {
        date: date ? formatDateTime(date, i18n.language) : '',
        point: order.pickupPoint?.name ?? '',
        amount: formatMoney(order.refundable, i18n.language),
      })}
      {needsHelp && (
        <>
          {' '}
          <Link to={routes.contact}>{t('orderNext.contact')}</Link>
        </>
      )}
    </Alert>
  );
};
