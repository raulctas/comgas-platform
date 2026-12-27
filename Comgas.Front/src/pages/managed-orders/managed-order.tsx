import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { OrderLinesTable } from 'components/order-lines-table';
import { PageLoader } from 'components/page-loader';
import { Badge, PanelLog, PanelPage, PanelSection, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ManagedOrder as ManagedOrderData } from 'interfaces/managed-orders';
import { formatDateTime } from 'libs/format';
import { useCurrentUser } from 'queries/accounts';
import { useManagedOrder } from 'queries/managed-orders';

import { ChangeStatusForm } from './change-status';
import { CancelOrder } from './cancel-order';
import { OrderContacts } from './order-contacts';
import { OrderCylinders } from './order-cylinders';
import { OrderData } from './order-data';
import { OrderNotes } from './order-notes';
import { OrderRefund } from './order-refund';
import { OrderStatusBadge } from './order-status-badge';
import { StaffOnly } from './staff-only';

/** Un cambio de estado o lo que pasó sin cambiarlo. */
const eventLabel = (event: ManagedOrderData['timeline'][number]) => {
  if (event.status) return `orderStatus.${event.status}`;
  if (event.isNotCollected) return 'managedOrders.detail.notCollectedEvent';
  if (event.isRefund) return 'managedOrders.refund.event';
  if (event.isCylinderReplaced) return 'managedOrders.cylinders.event';
  return 'managedOrders.detail.event';
};

const OrderDetail = ({ reservationCode }: { reservationCode: string }) => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('managedOrders.detail.title', { code: reservationCode }));
  const order = useManagedOrder(reservationCode);
  /** La dirección solo consulta. */
  const canManage = useCurrentUser().data?.role !== 'AdministrativeDirector';
  const [conflict, setConflict] = useState(false);
  // Las notas y los contactos tienen su propio apartado.
  const history = order.data?.timeline.filter((event) => !event.isNote && !event.isContact) ?? [];

  // Al cancelarlo, lo primero es el dinero; en el resto queda a un lado.
  const isCancelled = order.data?.status === 'Cancelled' || order.data?.status === 'Refunded';

  return (
    <PanelPage
      title={t('managedOrders.detail.title', { code: reservationCode })}
      back={{ to: routes.accountOrders, label: t('managedOrders.detail.back') }}
      badges={
        order.data && (
          <>
            <OrderStatusBadge status={order.data.status} />
            {order.data.isTest && <Badge tone="test">{t('managedOrders.test.badge')}</Badge>}
            {order.data.status === 'ReadyForPickup' && order.data.isNotCollected && (
              <Badge tone="error">{t('managedOrders.notCollected')}</Badge>
            )}
            {order.data.isDelayed && <Badge tone="error">{t('managedOrders.delayed')}</Badge>}
            <span className={panelStyles.meta}>
              {t('managedOrders.detail.createdAt')}{' '}
              {formatDateTime(order.data.createdAt, i18n.language)}
            </span>
          </>
        )
      }
    >
      {order.isPending && <PageLoader label={t('managedOrders.loading')} />}
      {order.isError && <Alert variant="error">{t('managedOrders.detail.notFound')}</Alert>}
      {order.data && (
        <>
          <div className={panelStyles.layout}>
            <div className={panelStyles.statusArea}>
              {order.data.isTest && (
                <Alert variant="warning">{t('managedOrders.test.notice')}</Alert>
              )}
              {order.data.status === 'Placed' && (
                <Alert variant="info">{t('managedOrders.changeStatus.unpaid')}</Alert>
              )}
              {conflict && (
                <Alert variant="error">{t('managedOrders.changeStatus.conflict')}</Alert>
              )}
              {isCancelled && <OrderRefund order={order.data} />}
              {canManage && order.data.allowedStatuses.length > 0 && (
                <PanelSection title={t('managedOrders.changeStatus.title')}>
                  {order.data.status === 'ReadyForPickup' && (
                    <div className={panelStyles.actions}>
                      <ButtonLink to={routes.accountDeliverOrder(order.data.reservationCode)}>
                        {t('deliverOrder.deliverThis')}
                      </ButtonLink>
                    </div>
                  )}
                  <ChangeStatusForm
                    order={order.data}
                    onChanged={() => setConflict(false)}
                    onConflict={() => setConflict(true)}
                  />
                </PanelSection>
              )}
            </div>

            <div className={panelStyles.main}>
              <PanelSection title={t('managedOrders.detail.data')}>
                <OrderData order={order.data} />
              </PanelSection>

              <PanelSection title={t('managedOrders.detail.products')}>
                <OrderLinesTable lines={order.data.lines} total={order.data.total} />
              </PanelSection>

              <PanelSection title={t('managedOrders.detail.timeline')}>
                <PanelLog
                  entries={history.map((event) => ({
                    id: `${event.occurredAt}-${event.status ?? ''}`,
                    at: event.occurredAt,
                    author: event.author,
                    text: `${t(eventLabel(event))}${event.note ? `: ${event.note}` : ''}`,
                  }))}
                />
              </PanelSection>
            </div>

            <div className={panelStyles.side}>
              <OrderCylinders order={order.data} canManage={canManage} />
              <OrderContacts order={order.data} canManage={canManage} />
              <OrderNotes order={order.data} canManage={canManage} />
              {!isCancelled && <OrderRefund order={order.data} />}
              {canManage && order.data.canBeCancelled && <CancelOrder order={order.data} />}
            </div>
          </div>
        </>
      )}
    </PanelPage>
  );
};

/** /account/orders/:reservationCode: ficha completa del pedido (gestores). */
export const ManagedOrder = () => {
  const { reservationCode = '' } = useParams();
  return (
    <StaffOnly roles={['Manager', 'Administrator', 'AdministrativeDirector']}>
      <OrderDetail reservationCode={reservationCode} />
    </StaffOnly>
  );
};
