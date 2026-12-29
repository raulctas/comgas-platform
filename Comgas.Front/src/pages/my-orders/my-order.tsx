import { Lock } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useParams, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { OrderLinesTable } from 'components/order-lines-table';
import { PageLoader } from 'components/page-loader';
import { PanelLog, PanelPage, PanelSection, panelStyles } from 'components/panel';
import { PickupPointCard } from 'components/pickup-point-card';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { OrderStatus } from 'interfaces/managed-orders';
import { isPreparing } from 'libs/order-status';
import { formatDateTime, formatMoney } from 'libs/format';
import { CustomerOrder, useCustomerOrder } from 'queries/customer-orders';
import { usePayOrder } from 'queries/payments';

import { CustomerOnly } from '../account/customer-only';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';
import styles from './my-order.module.css';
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
  const { pickupPerson, messenger, emptyCylinders, reservationCode, hasPickupCode } = order;

  return (
    <PanelSection title={t('myOrders.bring.title')}>
      <ul className={styles.bring}>
        {messenger ? (
          <li>{t('myOrders.bring.messengerId', { name: messenger.fullName })}</li>
        ) : (
          <li>{t('myOrders.bring.id', { name: pickupPerson.fullName })}</li>
        )}
        <li>
          {t(hasPickupCode ? 'myOrders.bring.qr' : 'myOrders.bring.code', {
            code: reservationCode,
          })}
        </li>
        {emptyCylinders > 0 && <li>{t('myOrders.bring.cylinders', { count: emptyCylinders })}</li>}
      </ul>
      {!messenger && <p>{t('myOrders.bring.other', { name: pickupPerson.fullName })}</p>}
      <p>{t('myOrders.bring.check')}</p>
    </PanelSection>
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
    <PanelPage
      title={t('managedOrders.detail.title', { code: reservationCode })}
      back={{ to: routes.myOrders, label: t('myOrders.back') }}
      badges={order.data && <OrderStatusBadge status={order.data.status} />}
      action={order.data && <RepeatOrderLink order={order.data} />}
    >
      {order.isPending && <PageLoader label={t('managedOrders.loading')} />}
      {order.isError && <Alert variant="error">{t('managedOrders.detail.notFound')}</Alert>}
      {order.data && (
        <>
          <OrderNews order={order.data} />
          {order.data.canPay && (
            <div className={panelStyles.actions}>
              <PayOrder order={order.data} />
            </div>
          )}
          <OrderProgress status={order.data.status} />
          <div className={panelStyles.layout}>
            <div className={panelStyles.main}>
              {order.data.hasPickupCode && <PickupCodeCard order={order.data} />}
              {TO_COLLECT.includes(order.data.status) && <WhatToBring order={order.data} />}
              <PanelSection title={t('managedOrders.detail.products')}>
                <OrderLinesTable lines={order.data.lines} total={order.data.total} />
              </PanelSection>
              <PanelSection title={t('managedOrders.detail.timeline')}>
                <PanelLog
                  entries={order.data.timeline.map((event) => ({
                    id: `${event.occurredAt}-${event.status ?? ''}`,
                    at: event.occurredAt,
                    text: event.status
                      ? t(`orderStatus.${event.status}`)
                      : t('managedOrders.detail.event'),
                  }))}
                />
              </PanelSection>
            </div>
            <div className={panelStyles.side}>
              {order.data.pickupPoint && (
                <section aria-labelledby="order-where">
                  <h2 id="order-where" className="visually-hidden">
                    {t('managedOrders.detail.pickupPoint')}
                  </h2>
                  <PickupPointCard pickupPoint={order.data.pickupPoint} />
                </section>
              )}
              <PanelSection title={t('managedOrders.detail.order')}>
                <dl className={panelStyles.data}>
                  <Row
                    label={t('managedOrders.detail.createdAt')}
                    value={date(order.data.createdAt)}
                  />
                  <Row label={t('managedOrders.detail.paidAt')} value={date(order.data.paidAt)} />
                  <Row
                    label={t(
                      `managedOrders.detail.${isPreparing(order.data.status) ? 'readyBy' : 'pickupFrom'}`,
                    )}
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
                  <Row
                    label={t('managedOrders.detail.contract')}
                    value={order.data.contractNumber}
                  />
                  <Row
                    label={t('managedOrders.detail.pickupPerson')}
                    value={`${order.data.pickupPerson.fullName} (${order.data.pickupPerson.nationalIdMasked})`}
                  />
                  <Row
                    label={t('managedOrders.detail.messenger')}
                    value={
                      order.data.messenger &&
                      `${order.data.messenger.fullName} (${order.data.messenger.nationalIdMasked})`
                    }
                  />
                </dl>
              </PanelSection>
            </div>
          </div>
        </>
      )}
    </PanelPage>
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
