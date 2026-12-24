import { useState } from 'react';
import { ArrowLeft } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ManagedOrder as ManagedOrderData } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';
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
  const [conflict, setConflict] = useState(false);
  const date = (iso: string | null) => (iso ? formatDateTime(iso, i18n.language) : null);
  const money = formatMoney;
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
              {order.data.status === 'Placed' && (
                <Alert variant="info">{t('managedOrders.changeStatus.unpaid')}</Alert>
              )}
              {conflict && (
                <Alert variant="error">{t('managedOrders.changeStatus.conflict')}</Alert>
              )}
              {isCancelled && <OrderRefund order={order.data} />}
              {order.data.allowedStatuses.length > 0 && (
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
                <table className={styles.lines}>
                  <thead>
                    <tr>
                      <th scope="col">{t('managedOrders.detail.product')}</th>
                      <th scope="col">{t('managedOrders.detail.quantity')}</th>
                      <th scope="col">{t('managedOrders.detail.unitPrice')}</th>
                      <th scope="col">{t('managedOrders.detail.lineTotal')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {order.data.lines.map((line) => (
                      <tr key={line.slug}>
                        <td>{t(`products.items.${line.slug}.name`)}</td>
                        <td>{line.quantity}</td>
                        <td>{money(line.unitPrice, i18n.language)}</td>
                        <td>{money(line.lineTotal, i18n.language)}</td>
                      </tr>
                    ))}
                  </tbody>
                  <tfoot>
                    <tr>
                      <th scope="row" colSpan={3}>
                        {t('managedOrders.detail.total')}
                      </th>
                      <td>{money(order.data.total, i18n.language)}</td>
                    </tr>
                  </tfoot>
                </table>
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
              <OrderCylinders order={order.data} />
              <OrderContacts order={order.data} />
              <OrderNotes order={order.data} />
              {!isCancelled && <OrderRefund order={order.data} />}
              {order.data.canBeCancelled && <CancelOrder order={order.data} />}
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
    <StaffOnly>
      <OrderDetail reservationCode={reservationCode} />
    </StaffOnly>
  );
};
