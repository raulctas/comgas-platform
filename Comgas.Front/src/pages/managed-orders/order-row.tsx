import { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { OrderCard, orderCardStyles } from 'components/order-card';
import { Badge, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import type { ManagedOrderSummary } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';

import { OrderStatusBadge } from './order-status-badge';

/** Un pedido en una lista del panel; lleva a su ficha. */
export const OrderRow = ({ order, action }: { order: ManagedOrderSummary; action?: ReactNode }) => {
  const { t, i18n } = useTranslation();
  const isReady = order.status === 'ReadyForPickup';

  return (
    <OrderCard
      facts={[
        { label: t('managedOrders.detail.order'), value: order.reservationCode },
        {
          label: t('managedOrders.detail.createdAt'),
          value: (
            <time dateTime={order.createdAt}>{formatDateTime(order.createdAt, i18n.language)}</time>
          ),
        },
        { label: t('managedOrders.detail.total'), value: formatMoney(order.total, i18n.language) },
        { label: t('managedOrders.detail.pickupPoint'), value: order.pickupPointName },
        { label: t('managedOrders.detail.contract'), value: order.contractNumber },
      ]}
      badges={
        <>
          {/* «Sin recoger» y «Atascado» sustituyen a la etiqueta del estado: ya se lee en la fila. */}
          {order.isDelayed || (isReady && order.isNotCollected) ? (
            <Badge tone="error">
              {t(order.isDelayed ? 'managedOrders.delayed' : 'managedOrders.notCollected')}
            </Badge>
          ) : (
            <OrderStatusBadge status={order.status} />
          )}
          {order.isTest && <Badge tone="test">{t('managedOrders.test.badge')}</Badge>}
        </>
      }
      aside={
        <div className={orderCardStyles.details}>
          <p>
            {/* Con acciones, el teléfono es el botón de llamar. */}
            {t('managedOrders.collects', { name: order.pickupFullName })}
            {!action && ` · ${order.pickupPhone}`}
          </p>
          {isReady && order.pickupAvailableFrom && (
            <p className={panelStyles.meta}>
              {t('managedOrders.pickupFrom', {
                date: formatDateTime(order.pickupAvailableFrom, i18n.language),
              })}
            </p>
          )}
          {order.isDelayed && (
            <p className={panelStyles.warning}>
              {t('managedOrders.delayedSince', {
                status: t(`orderStatus.${order.status}`),
                date: formatDateTime(order.statusSince, i18n.language),
              })}
            </p>
          )}
          {order.pendingRefund && (
            <p className={panelStyles.warning}>
              {t('managedOrders.refund.pending', {
                amount: formatMoney(order.pendingRefund, i18n.language),
              })}
            </p>
          )}
          {order.lastContact ? (
            <p className={panelStyles.meta}>
              {t('managedOrders.lastContact', {
                result: t(`managedOrders.contacts.results.${order.lastContact.result}`),
                date: formatDateTime(order.lastContact.occurredAt, i18n.language),
              })}
            </p>
          ) : (
            isReady &&
            order.isNotCollected && (
              <p className={panelStyles.warning}>{t('managedOrders.notContacted')}</p>
            )
          )}
        </div>
      }
      actions={action}
    >
      <Link
        to={routes.accountOrder(order.reservationCode)}
        className={`${orderCardStyles.title} ${orderCardStyles.link}`}
      >
        {order.holderFullName}
      </Link>
      <p>{order.productsSummary}</p>
    </OrderCard>
  );
};
