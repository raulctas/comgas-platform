import { ArrowLeft } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatDateTime, formatMoney } from 'libs/format';
import { useCustomerOrder } from 'queries/customer-orders';

import { CustomerOnly } from '../account-contracts/customer-only';
import styles from '../managed-orders/managed-orders.module.css';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';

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
  const order = useCustomerOrder(reservationCode);
  const date = (iso: string | null) => (iso ? formatDateTime(iso, i18n.language) : null);

  return (
    <div className={styles.page}>
      <Link to={routes.myOrders} className={styles.back}>
        <ArrowLeft aria-hidden="true" />
        {t('myOrders.back')}
      </Link>
      {order.isPending && <PageLoader label={t('managedOrders.loading')} />}
      {order.isError && <Alert variant="error">{t('managedOrders.detail.notFound')}</Alert>}
      {order.data && (
        <>
          <header className={styles.detailHeader}>
            <h1>{t('managedOrders.detail.title', { code: order.data.reservationCode })}</h1>
            <OrderStatusBadge status={order.data.status} />
          </header>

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
              </dl>
            </section>

            <section className={styles.card}>
              <h2>{t('managedOrders.detail.holder')}</h2>
              <dl className={styles.details}>
                <Row label={t('managedOrders.detail.contract')} value={order.data.contractNumber} />
                <Row label={t('managedOrders.detail.name')} value={order.data.holderMaskedName} />
                <Row
                  label={t('managedOrders.detail.address')}
                  value={`${order.data.municipalityName} (${order.data.provinceName})`}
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
                  value={order.data.pickupPerson.nationalIdMasked}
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
                      <td>{formatMoney(line.unitPrice, i18n.language)}</td>
                      <td>{formatMoney(line.lineTotal, i18n.language)}</td>
                    </tr>
                  ))}
                </tbody>
                <tfoot>
                  <tr>
                    <th scope="row" colSpan={3}>
                      {t('managedOrders.detail.total')}
                    </th>
                    <td>{formatMoney(order.data.total, i18n.language)}</td>
                  </tr>
                </tfoot>
              </table>
            </section>

            <section className={`${styles.card} ${styles.wide}`}>
              <h2>{t('managedOrders.detail.timeline')}</h2>
              <ol className={styles.timeline}>
                {order.data.timeline.map((event) => (
                  <li key={`${event.occurredAt}-${event.status ?? ''}`}>
                    <time dateTime={event.occurredAt}>{date(event.occurredAt)}</time>
                    <span>
                      {event.status
                        ? t(`orderStatus.${event.status}`)
                        : t('managedOrders.detail.event')}
                    </span>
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

/** /account/my-orders/:reservationCode: ficha de un pedido de la cuenta. */
export const MyOrder = () => {
  const { reservationCode = '' } = useParams();
  return (
    <CustomerOnly>
      <OrderDetail reservationCode={reservationCode} />
    </CustomerOnly>
  );
};
