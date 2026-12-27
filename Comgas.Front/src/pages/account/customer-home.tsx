import { ArrowRight, ShoppingCart } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { panelStyles, PanelSection } from 'components/panel';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { useCustomerOrder, useCustomerOrders } from 'queries/customer-orders';

import { localized } from 'libs/format';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';
import { OrderNext } from '../my-orders/order-next';
import { RepeatOrderLink } from '../my-orders/repeat-order-link';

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
      <p className={panelStyles.actions}>
        <strong>{t('managedOrders.detail.title', { code: reservationCode })}</strong>
        <OrderStatusBadge status={order.data.status} />
      </p>
      <p>
        {order.data.lines
          .map(({ name, quantity }) => `${quantity} × ${localized(name, i18n.language)}`)
          .join(' · ')}
      </p>
      <OrderNext order={order.data} />
      <div className={panelStyles.actions}>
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
    <PanelSection title={t(last ? 'accountPage.home.lastOrder' : 'accountPage.home.start')}>
      {orders.isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
      {last && <LastOrder reservationCode={last.reservationCode} />}
      {orders.data && !last && (
        <>
          <p>{t('accountPage.home.noOrders')}</p>
          <div className={panelStyles.actions}>
            <ButtonLink to={routes.buy} iconStart={<ShoppingCart aria-hidden="true" size={18} />}>
              {t('myOrders.buy')}
            </ButtonLink>
          </div>
        </>
      )}
    </PanelSection>
  );
};
