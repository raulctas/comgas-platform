import { Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { Pager, PanelPage, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatDateTime, formatMoney } from 'libs/format';
import {
  type CustomerOrderList,
  type CustomerOrderSummary,
  useCustomerOrders,
} from 'queries/customer-orders';

import { CustomerOnly } from '../account/customer-only';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';
import styles from './my-orders.module.css';
import { RepeatOrderLink } from './repeat-order-link';

/** La página de cada listado, en la dirección: así se conserva al volver de un pedido. */
const PAGE_PARAMS: Record<CustomerOrderList, string> = { pending: 'page', history: 'historyPage' };

const useOrderList = (list: CustomerOrderList) => {
  const [params, setParams] = useSearchParams();
  const param = PAGE_PARAMS[list];
  const pageIndex = Math.max(0, Number.parseInt(params.get(param) ?? '0', 10) || 0);
  const orders = useCustomerOrders(pageIndex, true, list);
  const goTo = (page: number) =>
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (page) next.set(param, String(page));
      else next.delete(param);
      return next;
    });
  return {
    list,
    pageIndex,
    goTo,
    page: orders.data,
    isPending: orders.isPending,
    isError: orders.isError,
  };
};

const OrderItem = ({ order }: { order: CustomerOrderSummary }) => {
  const { t, i18n } = useTranslation();
  return (
    <li className={`${panelStyles.item} ${panelStyles.clickable}`}>
      <Link to={routes.myOrder(order.reservationCode)} className={panelStyles.itemHead}>
        <span className={panelStyles.itemMain}>
          <span className={panelStyles.itemTitle}>{order.reservationCode}</span>
          <span className={panelStyles.meta}>
            {t('myOrders.collects', { point: order.pickupPointName, name: order.pickupFullName })}
          </span>
          <span className={panelStyles.meta}>
            {t('myOrders.items', { count: order.itemsQuantity })}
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

/** Uno de los dos listados, con su título, cuántos hay y sus páginas. */
const OrderSection = ({ list, pageIndex, goTo, page }: ReturnType<typeof useOrderList>) => {
  const { t } = useTranslation();
  if (!page) return null;
  const titleId = `orders-${list}`;
  return (
    <section className={styles.list} aria-labelledby={titleId}>
      <div className={styles.head}>
        <h2 id={titleId}>{t(`myOrders.lists.${list}.title`)}</h2>
        {page.totalCount > 0 && (
          <p className={panelStyles.meta}>{t('managedOrders.count', { count: page.totalCount })}</p>
        )}
      </div>
      {page.totalCount === 0 ? (
        <p className={panelStyles.meta}>{t(`myOrders.lists.${list}.empty`)}</p>
      ) : (
        <ul className={panelStyles.list}>
          {page.items.map((order) => (
            <OrderItem key={order.reservationCode} order={order} />
          ))}
        </ul>
      )}
      <Pager pageIndex={pageIndex} totalPages={page.totalPages} onChange={goTo} />
    </section>
  );
};

const OrderLists = () => {
  const { t } = useTranslation();
  usePageTitle(t('myOrders.title'));
  const lists = [useOrderList('pending'), useOrderList('history')];
  const isPending = lists.some((list) => list.isPending);
  const isError = lists.some((list) => list.isError);
  const isEmpty = lists.every(({ page }) => page?.totalCount === 0);

  return (
    <PanelPage title={t('myOrders.title')}>
      {isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
      {isPending && !isError && <PageLoader label={t('managedOrders.loading')} />}
      {isEmpty && (
        <EmptyState
          icon={<Package />}
          title={t('myOrders.empty')}
          action={<ButtonLink to={routes.buy}>{t('myOrders.buy')}</ButtonLink>}
        />
      )}
      {!isPending && !isEmpty && lists.map((list) => <OrderSection key={list.list} {...list} />)}
    </PanelPage>
  );
};

/** /account/my-orders: los pedidos pendientes del cliente y su historial, los más antiguos primero. */
export const MyOrders = () => (
  <CustomerOnly>
    <OrderLists />
  </CustomerOnly>
);
