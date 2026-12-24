import { ArrowLeft, Lock } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useParams, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { PickupPointCard } from 'components/pickup-point-card';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { OrderStatus } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';
import { CustomerOrder, useCustomerOrder } from 'queries/customer-orders';
import { usePayOrder } from 'queries/payments';

import { CustomerOnly } from '../account-contracts/customer-only';
import styles from '../managed-orders/managed-orders.module.css';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';
import orderStyles from './my-order.module.css';
import { OrderNext } from './order-next';
import { OrderProgress } from './order-progress';
import { PickupCodeCard } from './pickup-code-card';
import { RepeatOrderLink } from './repeat-order-link';

const Row = ({ label, value }: { label: string; value: string | null }) =>
  value ? (
    <div>
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  ) : null;

/** Pedidos que aún hay que ir a recoger. */
const TO_COLLECT: OrderStatus[] = ['Placed', 'Paid', 'InWarehouse', 'ReadyForPickup', 'Incident'];

const WhatToBring = ({ order }: { order: CustomerOrder }) => {
  const { t } = useTranslation();
  const { pickupPerson, emptyCylinders, reservationCode, hasPickupCode } = order;

  return (
    <section className={styles.card}>
      <h2>{t('myOrders.bring.title')}</h2>
      <ul className={orderStyles.bring}>
        <li>
          {t(pickupPerson.isHolder ? 'myOrders.bring.holderId' : 'myOrders.bring.otherId', {
            name: pickupPerson.fullName,
          })}
        </li>
        <li>
          {t(hasPickupCode ? 'myOrders.bring.qr' : 'myOrders.bring.code', {
            code: reservationCode,
          })}
        </li>
        {emptyCylinders > 0 && <li>{t('myOrders.bring.cylinders', { count: emptyCylinders })}</li>}
      </ul>
    </section>
  );
};

/** Pagar un pedido que se quedó sin pagar, o volver a intentarlo si el pago falló. */
const PayOrder = ({ order }: { order: CustomerOrder }) => {
  const { t, i18n } = useTranslation();
  const pay = usePayOrder();

  return (
    <>
      {pay.isError && <Alert variant="error">{t('myOrders.payment.startError')}</Alert>}
      <Button
        size="lg"
        disabled={pay.isPending}
        onClick={() => pay.mutate(order.reservationCode)}
        iconStart={<Lock aria-hidden="true" size={18} />}
      >
        {t('buyPage.payer.pay', { total: formatMoney(order.total, i18n.language) })}
      </Button>
    </>
  );
};

/**
 * Qué pasa ahora con el pedido y, al volver de la pasarela (?payment=), el resultado. Manda
 * el estado del pedido, no la dirección.
 */
const OrderNews = ({ order }: { order: CustomerOrder }) => {
  const { t } = useTranslation();
  const [searchParams] = useSearchParams();
  const result = searchParams.get('payment');

  if (result === 'failed' && order.canPay) {
    return (
      <Alert variant="error" title={t('myOrders.payment.failedTitle')}>
        {t('myOrders.payment.failedText')}
      </Alert>
    );
  }
  return (
    <>
      {result === 'ok' && order.paidAt && (
        <Alert variant="success" title={t('myOrders.payment.okTitle')}>
          {t('myOrders.payment.okText')}
        </Alert>
      )}
      <OrderNext order={order} />
    </>
  );
};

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

          <OrderNews order={order.data} />
          <OrderProgress status={order.data.status} />
          <div className={orderStyles.actions}>
            {order.data.canPay && <PayOrder order={order.data} />}
            <RepeatOrderLink order={order.data} />
          </div>

          <div className={styles.sections}>
            {order.data.hasPickupCode && (
              <PickupCodeCard reservationCode={order.data.reservationCode} />
            )}
            {order.data.pickupPoint && (
              <section aria-labelledby="order-where">
                <h2 id="order-where" className="visually-hidden">
                  {t('managedOrders.detail.pickupPoint')}
                </h2>
                <PickupPointCard pickupPoint={order.data.pickupPoint} />
              </section>
            )}
            {TO_COLLECT.includes(order.data.status) && <WhatToBring order={order.data} />}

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
                  label={t('managedOrders.refund.refunded')}
                  value={
                    order.data.refunded.amount > 0
                      ? formatMoney(order.data.refunded, i18n.language)
                      : null
                  }
                />
                <Row label={t('managedOrders.detail.contract')} value={order.data.contractNumber} />
                <Row label={t('managedOrders.detail.holder')} value={order.data.holderMaskedName} />
                <Row
                  label={t('managedOrders.detail.pickupPerson')}
                  value={`${order.data.pickupPerson.fullName} (${order.data.pickupPerson.nationalIdMasked})`}
                />
                <Row
                  label={t('managedOrders.detail.address')}
                  value={`${order.data.municipalityName} (${order.data.provinceName})`}
                />
              </dl>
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
