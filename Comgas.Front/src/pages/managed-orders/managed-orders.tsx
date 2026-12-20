import { ChevronLeft, ChevronRight, Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { OrdersTab } from 'interfaces/managed-orders';
import { formatDateTime, formatMoney } from 'libs/format';
import { useManagedOrders } from 'queries/managed-orders';

import styles from './managed-orders.module.css';
import { OrderStatusBadge } from './order-status-badge';
import { StaffOnly } from './staff-only';

const TABS: OrdersTab[] = ['open', 'history'];

const OrdersList = () => {
  const { t, i18n } = useTranslation();
  const [params, setParams] = useSearchParams();
  const tab: OrdersTab = params.get('tab') === 'history' ? 'history' : 'open';
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const orders = useManagedOrders(tab, pageIndex);
  usePageTitle(t(`managedOrders.tabs.${tab}`));

  const goTo = (next: { tab?: OrdersTab; page?: number }) => {
    const query = new URLSearchParams();
    const nextTab = next.tab ?? tab;
    if (nextTab === 'history') {
      query.set('tab', 'history');
    }
    if (next.page) {
      query.set('page', String(next.page));
    }
    setParams(query);
  };

  return (
    <div className={styles.page}>
      <h1>{t('managedOrders.title')}</h1>
      <div className={styles.tabs} role="tablist" aria-label={t('managedOrders.title')}>
        {TABS.map((item) => (
          <button
            key={item}
            type="button"
            role="tab"
            id={`orders-tab-${item}`}
            aria-selected={item === tab}
            aria-controls="orders-panel"
            className={styles.tab}
            onClick={() => goTo({ tab: item, page: 0 })}
          >
            {t(`managedOrders.tabs.${item}`)}
          </button>
        ))}
      </div>

      <div id="orders-panel" role="tabpanel" aria-labelledby={`orders-tab-${tab}`}>
        {orders.isPending && <PageLoader label={t('managedOrders.loading')} />}
        {orders.isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
        {orders.data && orders.data.items.length === 0 && (
          <EmptyState icon={<Package />} title={t(`managedOrders.empty.${tab}`)} />
        )}
        {orders.data && orders.data.items.length > 0 && (
          <>
            <p className={styles.count}>
              {t('managedOrders.count', { count: orders.data.totalCount })}
            </p>
            <ul className={styles.list}>
              {orders.data.items.map((order) => (
                <li key={order.reservationCode}>
                  <Link to={routes.accountOrder(order.reservationCode)} className={styles.row}>
                    <span className={styles.rowMain}>
                      <span className={styles.holder}>{order.holderFullName}</span>
                      <span className={styles.meta}>
                        {order.reservationCode} · {order.contractNumber}
                      </span>
                      <span className={styles.meta}>{order.productsSummary}</span>
                    </span>
                    <span className={styles.rowSide}>
                      <OrderStatusBadge status={order.status} />
                      <span className={styles.total}>
                        {formatMoney(order.total, i18n.language)}
                      </span>
                      <time className={styles.meta} dateTime={order.createdAt}>
                        {formatDateTime(order.createdAt, i18n.language)}
                      </time>
                    </span>
                  </Link>
                </li>
              ))}
            </ul>
            {orders.data.totalPages > 1 && (
              <nav className={styles.pager} aria-label={t('managedOrders.pages')}>
                <Button
                  variant="outline"
                  iconStart={<ChevronLeft aria-hidden="true" />}
                  disabled={pageIndex === 0}
                  onClick={() => goTo({ page: pageIndex - 1 })}
                >
                  {t('managedOrders.previous')}
                </Button>
                <span>
                  {t('managedOrders.page', {
                    page: pageIndex + 1,
                    total: orders.data.totalPages,
                  })}
                </span>
                <Button
                  variant="outline"
                  iconEnd={<ChevronRight aria-hidden="true" />}
                  disabled={pageIndex + 1 >= orders.data.totalPages}
                  onClick={() => goTo({ page: pageIndex + 1 })}
                >
                  {t('managedOrders.next')}
                </Button>
              </nav>
            )}
          </>
        )}
      </div>
    </div>
  );
};

/** /account/orders: pedidos abiertos e historial, los más recientes primero (gestores). */
export const ManagedOrders = () => (
  <StaffOnly>
    <OrdersList />
  </StaffOnly>
);
