import { useState } from 'react';
import { ArrowLeft } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatDateTime, formatMoney } from 'libs/format';
import { useManagedOrder } from 'queries/managed-orders';

import { ChangeStatusForm } from './change-status';
import styles from './managed-orders.module.css';
import { OrderNotes } from './order-notes';
import { OrderStatusBadge } from './order-status-badge';
import { StaffOnly } from './staff-only';

const Row = ({ label, value }: { label: string; value: string | null }) =>
  value ? (
    <div>
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  ) : null;

const OrderDetail = ({ reservationCode }: { reservationCode: string }) => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('managedOrders.detail.title', { code: reservationCode }));
  const order = useManagedOrder(reservationCode);
  const [conflict, setConflict] = useState(false);
  const date = (iso: string | null) => (iso ? formatDateTime(iso, i18n.language) : null);
  const money = formatMoney;
  // Las notas tienen su propio apartado.
  const history = order.data?.timeline.filter((event) => !event.isNote) ?? [];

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
          </header>

          {order.data.status === 'Placed' && (
            <Alert variant="info">{t('managedOrders.changeStatus.unpaid')}</Alert>
          )}
          {conflict && <Alert variant="error">{t('managedOrders.changeStatus.conflict')}</Alert>}
          {order.data.allowedStatuses.length > 0 && (
            <section className={styles.card} aria-labelledby="change-status">
              <h2 id="change-status">{t('managedOrders.changeStatus.title')}</h2>
              <ChangeStatusForm
                order={order.data}
                onChanged={() => setConflict(false)}
                onConflict={() => setConflict(true)}
              />
            </section>
          )}

          <OrderNotes order={order.data} />

          <div className={styles.sections}>
            <section className={styles.card}>
              <h2>{t('managedOrders.detail.order')}</h2>
              <dl className={styles.details}>
                <Row
                  label={t('managedOrders.detail.createdAt')}
                  value={date(order.data.createdAt)}
                />
                <Row label={t('managedOrders.detail.paidAt')} value={date(order.data.paidAt)} />
                <Row
                  label={t('managedOrders.detail.pickupFrom')}
                  value={date(order.data.pickupAvailableFrom)}
                />
                <Row
                  label={t('managedOrders.detail.deliveredAt')}
                  value={date(order.data.deliveredAt)}
                />
                <Row
                  label={t('managedOrders.detail.cancelledAt')}
                  value={date(order.data.cancelledAt)}
                />
                <Row
                  label={t('managedOrders.detail.notCollected')}
                  value={order.data.isNotCollected ? t('managedOrders.detail.yes') : null}
                />
              </dl>
            </section>

            <section className={styles.card}>
              <h2>{t('managedOrders.detail.holder')}</h2>
              <dl className={styles.details}>
                <Row label={t('managedOrders.detail.contract')} value={order.data.contractNumber} />
                <Row label={t('managedOrders.detail.name')} value={order.data.holder.fullName} />
                <Row
                  label={t('managedOrders.detail.nationalId')}
                  value={order.data.holder.nationalId}
                />
                <Row label={t('managedOrders.detail.phone')} value={order.data.holder.phone} />
                <Row label={t('managedOrders.detail.email')} value={order.data.holder.email} />
                <Row
                  label={t('managedOrders.detail.address')}
                  value={`${order.data.holder.address}, ${order.data.municipalityName} (${order.data.provinceName})`}
                />
              </dl>
            </section>

            <section className={styles.card}>
              <h2>{t('managedOrders.detail.payer')}</h2>
              <dl className={styles.details}>
                <Row label={t('managedOrders.detail.name')} value={order.data.payer.fullName} />
                <Row label={t('managedOrders.detail.email')} value={order.data.payer.email} />
                <Row label={t('managedOrders.detail.phone')} value={order.data.payer.phone} />
                <Row
                  label={t('managedOrders.detail.country')}
                  value={
                    new Intl.DisplayNames([i18n.language], { type: 'region' }).of(
                      order.data.payer.countryId,
                    ) ?? order.data.payer.countryId
                  }
                />
              </dl>
            </section>

            <section className={styles.card}>
              <h2>{t('managedOrders.detail.pickupPerson')}</h2>
              <dl className={styles.details}>
                <Row
                  label={t('managedOrders.detail.name')}
                  value={order.data.pickupPerson.fullName}
                />
                <Row
                  label={t('managedOrders.detail.nationalId')}
                  value={order.data.pickupPerson.nationalId}
                />
                <Row
                  label={t('managedOrders.detail.collectedBy')}
                  value={t(
                    order.data.pickupPerson.isHolder
                      ? 'managedOrders.detail.collectedByHolder'
                      : 'managedOrders.detail.collectedByOther',
                  )}
                />
              </dl>
            </section>

            <section className={styles.card}>
              <h2>{t('managedOrders.detail.pickupPoint')}</h2>
              {order.data.pickupPoint && (
                <p>
                  <strong>{order.data.pickupPoint.name}</strong>
                  <br />
                  {order.data.pickupPoint.address}, {order.data.pickupPoint.municipalityName}
                </p>
              )}
            </section>

            <section className={`${styles.card} ${styles.wide}`}>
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

            <section className={`${styles.card} ${styles.wide}`}>
              <h2>{t('managedOrders.detail.timeline')}</h2>
              <ol className={styles.timeline}>
                {history.map((event) => (
                  <li key={`${event.occurredAt}-${event.status ?? ''}`}>
                    <time dateTime={event.occurredAt}>{date(event.occurredAt)}</time>
                    <span>
                      {event.status
                        ? t(`orderStatus.${event.status}`)
                        : t('managedOrders.detail.event')}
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
