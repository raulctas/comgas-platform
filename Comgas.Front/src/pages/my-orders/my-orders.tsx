import { Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { Pager, PanelCount, PanelPage, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatDateTime, formatMoney } from 'libs/format';
import { useCustomerOrders } from 'queries/customer-orders';

import { CustomerOnly } from '../account/customer-only';
import { RepeatOrderLink } from './repeat-order-link';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';

const OrdersList = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('myOrders.title'));
  const [params, setParams] = useSearchParams();
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const orders = useCustomerOrders(pageIndex);
  const goTo = (page: number) => setParams(page ? { page: String(page) } : {});

  return (
    <PanelPage title={t('myOrders.title')}>
      {orders.isPending && <PageLoader label={t('managedOrders.loading')} />}
      {orders.isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
      {orders.data && orders.data.items.length === 0 && (
        <EmptyState
          icon={<Package />}
          title={t('myOrders.empty')}
          action={<ButtonLink to={routes.buy}>{t('myOrders.buy')}</ButtonLink>}
        />
      )}
      {orders.data && orders.data.items.length > 0 && (
        <>
          <PanelCount>{t('managedOrders.count', { count: orders.data.totalCount })}</PanelCount>
          <ul className={panelStyles.list}>
            {orders.data.items.map((order) => (
              <li
                key={order.reservationCode}
                className={`${panelStyles.item} ${panelStyles.clickable}`}
              >
                <Link to={routes.myOrder(order.reservationCode)} className={panelStyles.itemHead}>
                  <span className={panelStyles.itemMain}>
                    <span className={panelStyles.itemTitle}>{order.reservationCode}</span>
                    <span className={panelStyles.meta}>
                      {t('myOrders.collects', {
                        point: order.pickupPointName,
                        name: order.pickupFullName,
                      })}
                    </span>
                    <span className={panelStyles.meta}>
                      {t('myOrders.items', { count: order.itemsQuantity })}
                    </span>
                  </span>
                  <span className={panelStyles.itemAside}>
                    <OrderStatusBadge status={order.status} />
                    <span className={panelStyles.total}>
                      {formatMoney(order.total, i18n.language)}
                    </span>
                    <time className={panelStyles.meta} dateTime={order.createdAt}>
                      {formatDateTime(order.createdAt, i18n.language)}
                    </time>
                  </span>
                </Link>
                {order.status === 'Delivered' && (
                  <div className={panelStyles.actions}>
                    <RepeatOrderLink order={order} />
                  </div>
                )}
              </li>
            ))}
          </ul>
          <Pager pageIndex={pageIndex} totalPages={orders.data.totalPages} onChange={goTo} />
        </>
      )}
    </PanelPage>
  );
};

/** /account/my-orders: los pedidos del cliente, los más recientes primero. */
export const MyOrders = () => (
  <CustomerOnly>
    <OrdersList />
  </CustomerOnly>
);
