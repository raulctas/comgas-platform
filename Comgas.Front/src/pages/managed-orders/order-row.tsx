import { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Badge, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import type { ManagedOrderSummary } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';

import { OrderStatusBadge } from './order-status-badge';

/** Un pedido en una lista del panel; lleva a su ficha. La acción, si hay, va debajo del enlace. */
export const OrderRow = ({ order, action }: { order: ManagedOrderSummary; action?: ReactNode }) => {
  const { t, i18n } = useTranslation();
  const isReady = order.status === 'ReadyForPickup';

  const link = (
    <Link
      to={routes.accountOrder(order.reservationCode)}
      className={
        action
          ? panelStyles.itemHead
          : `${panelStyles.item} ${panelStyles.clickable} ${panelStyles.itemHead}`
      }
    >
      <span className={panelStyles.itemMain}>
        <span className={panelStyles.itemTitle}>{order.holderFullName}</span>
        <span className={panelStyles.meta}>
          {order.reservationCode} · {order.contractNumber}
        </span>
        <span className={panelStyles.meta}>{order.productsSummary}</span>
        <span className={panelStyles.meta}>
          {/* Con acciones, el teléfono es el botón de llamar. */}
          {t('managedOrders.collects', { name: order.pickupFullName })}
          {!action && ` · ${order.pickupPhone}`} · {order.pickupPointName}
        </span>
        {isReady && order.pickupAvailableFrom && (
          <span className={panelStyles.meta}>
            {t('managedOrders.pickupFrom', {
              date: formatDateTime(order.pickupAvailableFrom, i18n.language),
            })}
          </span>
        )}
        {order.isDelayed && (
          <span className={panelStyles.warning}>
            {t('managedOrders.delayedSince', {
              status: t(`orderStatus.${order.status}`),
              date: formatDateTime(order.statusSince, i18n.language),
            })}
          </span>
        )}
        {order.pendingRefund && (
          <span className={panelStyles.warning}>
            {t('managedOrders.refund.pending', {
              amount: formatMoney(order.pendingRefund, i18n.language),
            })}
          </span>
        )}
        {order.lastContact ? (
          <span className={panelStyles.meta}>
            {t('managedOrders.lastContact', {
              result: t(`managedOrders.contacts.results.${order.lastContact.result}`),
              date: formatDateTime(order.lastContact.occurredAt, i18n.language),
            })}
          </span>
        ) : (
          isReady &&
          order.isNotCollected && (
            <span className={panelStyles.warning}>{t('managedOrders.notContacted')}</span>
          )
        )}
      </span>
      <span className={panelStyles.itemAside}>
        {order.isTest && <Badge tone="test">{t('managedOrders.test.badge')}</Badge>}
        {/* «Sin recoger» y «Atascado» sustituyen a la etiqueta del estado: ya se lee en la fila. */}
        {order.isDelayed || (isReady && order.isNotCollected) ? (
          <Badge tone="error">
            {t(order.isDelayed ? 'managedOrders.delayed' : 'managedOrders.notCollected')}
          </Badge>
        ) : (
          <OrderStatusBadge status={order.status} />
        )}
        <span className={panelStyles.total}>{formatMoney(order.total, i18n.language)}</span>
        <time className={panelStyles.meta} dateTime={order.createdAt}>
          {formatDateTime(order.createdAt, i18n.language)}
        </time>
      </span>
    </Link>
  );

  return action ? (
    <div className={`${panelStyles.item} ${panelStyles.clickable}`}>
      {link}
      {action}
    </div>
  ) : (
    link
  );
};
