import { ArrowRight, Package, ShoppingCart } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { useCustomerOrder, useCustomerOrders } from 'queries/customer-orders';

import { localized } from 'libs/format';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';
import { OrderNext } from '../my-orders/order-next';
import { RepeatOrderLink } from '../my-orders/repeat-order-link';
import styles from './account.module.css';

const LastOrder = ({ reservationCode }: { reservationCode: string }) => {
  const { t, i18n } = useTranslation();
  const order = useCustomerOrder(reservationCode);

  if (order.isPending) {
    return <Spinner label={t('managedOrders.loading')} />;
  }
  if (order.isError) {
    return <Alert variant="error">{t('managedOrders.error')}</Alert>;
  }
  return (
    <>
      <p className={styles.orderTitle}>
        <strong>{t('managedOrders.detail.title', { code: reservationCode })}</strong>
        <OrderStatusBadge status={order.data.status} />
      </p>
      <p>
        {order.data.lines
          .map(({ name, quantity }) => `${localized(name, i18n.language)} × ${quantity}`)
          .join(' · ')}
      </p>
      <OrderNext order={order.data} />
      <div className={styles.actions}>
        <ButtonLink
          to={routes.myOrder(reservationCode)}
          iconEnd={<ArrowRight aria-hidden="true" size={18} />}
        >
          {t('accountPage.home.viewOrder')}
        </ButtonLink>
        <RepeatOrderLink order={order.data} />
        <ButtonLink to={routes.myOrders} variant="outline">
          {t('accountPage.home.allOrders')}
        </ButtonLink>
      </div>
    </>
  );
};

/** Inicio del cliente en Mi cuenta: su último pedido y qué toca hacer, o empezar a comprar. */
export const CustomerHome = () => {
  const { t } = useTranslation();
  const orders = useCustomerOrders(0);
  const last = orders.data?.items[0];

  if (orders.isPending) {
    return <Spinner label={t('common.loading')} />;
  }

  return (
    <section className={`${styles.card} ${styles.home}`} aria-labelledby="account-home">
      <h2 id="account-home">
        <Package aria-hidden="true" size={22} />
        {t(last ? 'accountPage.home.lastOrder' : 'accountPage.home.start')}
      </h2>
      {orders.isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
      {last && <LastOrder reservationCode={last.reservationCode} />}
      {orders.data && !last && (
        <>
          <p>{t('accountPage.home.noOrders')}</p>
          <div className={styles.actions}>
            <ButtonLink to={routes.buy} iconStart={<ShoppingCart aria-hidden="true" size={18} />}>
              {t('myOrders.buy')}
            </ButtonLink>
          </div>
        </>
      )}
    </section>
  );
};
