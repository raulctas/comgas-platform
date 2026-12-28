import { Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { Pager, PanelEmpty, PanelPage, panelStyles, PanelTabs } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatDateTime, formatMoney, localized } from 'libs/format';
import {
  type CustomerOrderList,
  type CustomerOrderSummary,
  useCustomerOrders,
} from 'queries/customer-orders';

import { CustomerOnly } from '../account/customer-only';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';
import { RepeatOrderLink } from './repeat-order-link';

const TABS: CustomerOrderList[] = ['pending', 'history'];

const OrderItem = ({ order }: { order: CustomerOrderSummary }) => {
  const { t, i18n } = useTranslation();
  return (
    <li className={`${panelStyles.item} ${panelStyles.clickable}`}>
      <Link to={routes.myOrder(order.reservationCode)} className={panelStyles.itemHead}>
        <span className={panelStyles.itemMain}>
          <span className={panelStyles.itemTitle}>{order.reservationCode}</span>
          <span className={panelStyles.meta}>
            {order.lines
              .map(({ name, quantity }) => `${quantity} × ${localized(name, i18n.language)}`)
              .join(', ')}
          </span>
          <span className={panelStyles.meta}>
            {t('myOrders.collects', { point: order.pickupPointName, name: order.pickupFullName })}
          </span>
        </span>
        <span className={panelStyles.itemAside}>
          <OrderStatusBadge status={order.status} />
          <span className={panelStyles.total}>{formatMoney(order.total, i18n.language)}</span>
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
  );
};

const OrderLists = () => {
  const { t } = useTranslation();
  usePageTitle(t('myOrders.title'));
  const [params, setParams] = useSearchParams();
  const tab: CustomerOrderList = params.get('tab') === 'history' ? 'history' : 'pending';
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const pageOf = (list: CustomerOrderList) => (list === tab ? pageIndex : 0);
  // Los dos: cada pestaña dice cuántos hay.
  const lists = {
    pending: useCustomerOrders(pageOf('pending'), true, 'pending'),
    history: useCustomerOrders(pageOf('history'), true, 'history'),
  };
  const [pending, history] = [lists.pending.data, lists.history.data];
  const page = lists[tab].data;

  /** En la dirección: así se conserva al volver de un pedido. */
  const goTo = (list: CustomerOrderList, next = 0) =>
    setParams({
      ...(list === 'history' && { tab: list }),
      ...(next > 0 && { page: String(next) }),
    });

  const content = () => {
    if (lists.pending.isError || lists.history.isError) {
      return <Alert variant="error">{t('managedOrders.error')}</Alert>;
    }
    if (!pending || !history || !page) {
      return <PageLoader label={t('managedOrders.loading')} />;
    }
    if (pending.totalCount + history.totalCount === 0) {
      return (
        <EmptyState
          icon={<Package />}
          title={t('myOrders.empty')}
          action={<ButtonLink to={routes.buy}>{t('myOrders.buy')}</ButtonLink>}
        />
      );
    }
    return (
      <PanelTabs
        id="my-orders"
        label={t('myOrders.title')}
        tabs={TABS.map((list) => ({
          value: list,
          label: `${t(`myOrders.lists.${list}.title`)} (${lists[list].data?.totalCount})`,
        }))}
        value={tab}
        onChange={(list) => goTo(list)}
      >
        {page.totalCount === 0 ? (
          <PanelEmpty icon={<Package />} title={t(`myOrders.lists.${tab}.empty`)} />
        ) : (
          <ul className={panelStyles.list}>
            {page.items.map((order) => (
              <OrderItem key={order.reservationCode} order={order} />
            ))}
          </ul>
        )}
        <Pager
          pageIndex={pageIndex}
          totalPages={page.totalPages}
          onChange={(next) => goTo(tab, next)}
        />
      </PanelTabs>
    );
  };

  return <PanelPage title={t('myOrders.title')}>{content()}</PanelPage>;
};

/** /account/my-orders: los pedidos pendientes del cliente y su historial, en dos pestañas, los más antiguos primero. */
export const MyOrders = () => (
  <CustomerOnly>
    <OrderLists />
  </CustomerOnly>
);
