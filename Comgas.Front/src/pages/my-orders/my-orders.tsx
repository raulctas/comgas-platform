import { ChevronLeft, ChevronRight, Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatDateTime, formatMoney } from 'libs/format';
import { personName, useAccountContracts } from 'queries/account-contracts';
import { useCustomerOrders } from 'queries/customer-orders';

import { CustomerOnly } from '../account-contracts/customer-only';
import styles from '../managed-orders/managed-orders.module.css';
import { RepeatOrderLink } from './repeat-order-link';
import { OrderStatusBadge } from '../managed-orders/order-status-badge';

const OrdersList = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('myOrders.title'));
  const [params, setParams] = useSearchParams();
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const orders = useCustomerOrders(pageIndex);
  const contracts = useAccountContracts();
  /** Para quién es el pedido, si sigue en la cuenta, y su municipio. */
  const destination = (contractNumber: string, municipalityName: string) => {
    const contract = contracts.data?.find((item) => item.contractNumber === contractNumber);
    return contract ? `${personName(contract)} · ${municipalityName}` : municipalityName;
  };
  const goTo = (page: number) => setParams(page ? { page: String(page) } : {});

  return (
    <div className={styles.page}>
      <h1>{t('myOrders.title')}</h1>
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
          <p className={styles.count}>
            {t('managedOrders.count', { count: orders.data.totalCount })}
          </p>
          <ul className={styles.list}>
            {orders.data.items.map((order) => (
              <li key={order.reservationCode} className={styles.row}>
                <Link to={routes.myOrder(order.reservationCode)} className={styles.rowLink}>
                  <span className={styles.rowMain}>
                    <span className={styles.holder}>{order.reservationCode}</span>
                    <span className={styles.meta}>
                      {destination(order.contractNumber, order.municipalityName)}
                    </span>
                    <span className={styles.meta}>
                      {t('myOrders.items', { count: order.itemsQuantity })}
                    </span>
                  </span>
                  <span className={styles.rowSide}>
                    <OrderStatusBadge status={order.status} />
                    <span className={styles.total}>{formatMoney(order.total, i18n.language)}</span>
                    <time className={styles.meta} dateTime={order.createdAt}>
                      {formatDateTime(order.createdAt, i18n.language)}
                    </time>
                  </span>
                </Link>
                {order.status === 'Delivered' && (
                  <div className={styles.rowAction}>
                    <RepeatOrderLink order={order} />
                  </div>
                )}
              </li>
            ))}
          </ul>
          {orders.data.totalPages > 1 && (
            <nav className={styles.pager} aria-label={t('managedOrders.pages')}>
              <Button
                variant="outline"
                iconStart={<ChevronLeft aria-hidden="true" />}
                disabled={pageIndex === 0}
                onClick={() => goTo(pageIndex - 1)}
              >
                {t('managedOrders.previous')}
              </Button>
              <span>
                {t('managedOrders.page', { page: pageIndex + 1, total: orders.data.totalPages })}
              </span>
              <Button
                variant="outline"
                iconEnd={<ChevronRight aria-hidden="true" />}
                disabled={pageIndex + 1 >= orders.data.totalPages}
                onClick={() => goTo(pageIndex + 1)}
              >
                {t('managedOrders.next')}
              </Button>
            </nav>
          )}
        </>
      )}
    </div>
  );
};

/** /account/my-orders: los pedidos del cliente, los más recientes primero. */
export const MyOrders = () => (
  <CustomerOnly>
    <OrdersList />
  </CustomerOnly>
);
