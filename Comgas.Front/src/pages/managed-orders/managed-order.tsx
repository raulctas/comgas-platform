import { useState } from 'react';
import { ArrowLeft } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { OrderLinesTable } from 'components/order-lines-table';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ManagedOrder as ManagedOrderData } from 'interfaces/managed-orders';
import { formatDateTime } from 'libs/format';
import { useCurrentUser } from 'queries/accounts';
import { useManagedOrder } from 'queries/managed-orders';

import { ChangeStatusForm } from './change-status';
import styles from './managed-orders.module.css';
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
  const date = (iso: string | null) => (iso ? formatDateTime(iso, i18n.language) : null);
  // Las notas y los contactos tienen su propio apartado.
  const history = order.data?.timeline.filter((event) => !event.isNote && !event.isContact) ?? [];

  // Al cancelarlo, lo primero es el dinero; en el resto queda a un lado.
  const isCancelled = order.data?.status === 'Cancelled' || order.data?.status === 'Refunded';

  return (
    <div className={styles.page}>
      <Link to={routes.accountOrders} className={styles.back}>
        <ArrowLeft aria-hidden="true" />
        {t('managedOrders.detail.back')}
      </Link>
      {order.isPending && <PageLoader label={t('managedOrders.loading')} />}
      {order.isError && <Alert variant="error">{t('managedOrders.detail.notFound')}</Alert>}
      {order.data && (
        <>
          <header className={styles.detailHeader}>
            <h1>{t('managedOrders.detail.title', { code: order.data.reservationCode })}</h1>
            <OrderStatusBadge status={order.data.status} />
            {order.data.isTest && (
              <span className={`${styles.status} ${styles.test}`}>
                {t('managedOrders.test.badge')}
              </span>
            )}
            {order.data.status === 'ReadyForPickup' && order.data.isNotCollected && (
              <span className={`${styles.status} ${styles.problem}`}>
                {t('managedOrders.notCollected')}
              </span>
            )}
            {order.data.isDelayed && (
              <span className={`${styles.status} ${styles.problem}`}>
                {t('managedOrders.delayed')}
              </span>
            )}
            <span className={styles.placedAt}>
              {t('managedOrders.detail.createdAt')} {date(order.data.createdAt)}
            </span>
          </header>

          <div className={styles.layout}>
            <div className={styles.statusArea}>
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
                <section className={styles.card} aria-labelledby="change-status">
                  <h2 id="change-status">{t('managedOrders.changeStatus.title')}</h2>
                  {order.data.status === 'ReadyForPickup' && (
                    <div className={styles.actions}>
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
                </section>
              )}
            </div>

            <div className={styles.main}>
              <section className={styles.card} aria-labelledby="order-data">
                <h2 id="order-data">{t('managedOrders.detail.data')}</h2>
                <OrderData order={order.data} />
              </section>

              <section className={styles.card}>
                <h2>{t('managedOrders.detail.products')}</h2>
                <OrderLinesTable lines={order.data.lines} total={order.data.total} />
              </section>

              <section className={styles.card}>
                <h2>{t('managedOrders.detail.timeline')}</h2>
                <ol className={styles.timeline}>
                  {history.map((event) => (
                    <li key={`${event.occurredAt}-${event.status ?? ''}`}>
                      <time dateTime={event.occurredAt}>{date(event.occurredAt)}</time>
                      <span>
                        {t(eventLabel(event))}
                        {event.note ? ` — ${event.note}` : ''}
                      </span>
                      {event.author && (
                        <span className={styles.author}>
                          {t('managedOrders.detail.by', { name: event.author })}
                        </span>
                      )}
                    </li>
                  ))}
                </ol>
              </section>
            </div>

            <div className={styles.side}>
              <OrderCylinders order={order.data} canManage={canManage} />
              <OrderContacts order={order.data} canManage={canManage} />
              <OrderNotes order={order.data} canManage={canManage} />
              {!isCancelled && <OrderRefund order={order.data} />}
              {canManage && order.data.canBeCancelled && <CancelOrder order={order.data} />}
            </div>
          </div>
        </>
      )}
    </div>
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
