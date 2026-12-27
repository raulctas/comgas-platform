import { QrCode } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ORDER_STATUSES_BY_TAB, type OrderStatus } from 'interfaces/managed-orders';
import { OrderRow, StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import {
  useDelayedOrders,
  useLatestOrders,
  useNotCollectedOrders,
  useOrderStatusCounts,
  usePendingRefundOrders,
} from 'queries/managed-orders';

import styles from './staff-dashboard.module.css';

/**
 * Cuántos pedidos hay: en total, abiertos, en cada estado abierto y entregados. Cada estado lleva a su listado.
 * Los de prueba no cuentan: se avisa si alguno está a la vista en la página.
 */
const Summary = ({ hasTestOrders }: { hasTestOrders: boolean }) => {
  const { t } = useTranslation();
  const counts = useOrderStatusCounts();

  if (counts.isPending) {
    return <PageLoader label={t('managedOrders.loading')} />;
  }
  if (counts.isError) {
    return <Alert variant="error">{t('staffDashboard.error')}</Alert>;
  }

  const find = (status: OrderStatus) => counts.data.find((item) => item.status === status);
  const sum = (items: { orders: number }[]) =>
    items.reduce((total, item) => total + item.orders, 0);
  const notCollected = find('ReadyForPickup')?.notCollected ?? 0;
  const delayed = counts.data.reduce((total, item) => total + item.delayed, 0);
  const open = counts.data.filter(({ status }) => ORDER_STATUSES_BY_TAB.open.includes(status));
  const cards = [
    ...ORDER_STATUSES_BY_TAB.open.map((status) => ({
      key: status as string,
      link: routes.accountOrdersByStatus(status),
      label: t(`orderStatus.${status}`),
      value: find(status)?.orders ?? 0,
      isProblem: status === 'Incident',
    })),
    {
      key: 'Delivered',
      link: routes.accountOrdersDelivered,
      label: t('staffDashboard.delivered'),
      value: find('Delivered')?.orders ?? 0,
      isProblem: false,
    },
    {
      key: 'NotCollected',
      link: routes.accountOrdersByStatus('NotCollected'),
      label: t('staffDashboard.notCollected'),
      value: notCollected,
      isProblem: true,
    },
    {
      key: 'Delayed',
      link: routes.accountOrdersByStatus('Delayed'),
      label: t('staffDashboard.delayed'),
      value: delayed,
      isProblem: true,
    },
    {
      key: 'RefundPending',
      link: routes.accountOrdersPendingRefund,
      label: t('staffDashboard.refundPending'),
      value: find('Cancelled')?.refundPending ?? 0,
      isProblem: true,
    },
  ];

  return (
    <section aria-labelledby="dashboard-status" className={styles.section}>
      <h2 id="dashboard-status">{t('staffDashboard.status')}</h2>
      <dl className={styles.totals}>
        <div>
          <dt>{t('staffDashboard.open')}</dt>
          <dd>{sum(open)}</dd>
        </div>
        <div>
          <dt>{t('staffDashboard.total')}</dt>
          <dd>{sum(counts.data)}</dd>
        </div>
      </dl>
      {hasTestOrders && <p className={styles.lead}>{t('staffDashboard.testOrders')}</p>}
      <ul className={styles.cards}>
        {cards.map(({ key, link, label, value, isProblem }) => (
          <li key={key}>
            <Link
              to={link}
              className={`${styles.card} ${isProblem && value > 0 ? styles.problem : ''}`}
            >
              <span className={styles.value}>{value}</span>
              <span>{label}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
};

type OrdersSectionProps = {
  id: string;
  title: string;
  lead?: string;
  /** Qué decir si no hay ninguno; sin él, la sección no se muestra vacía. */
  empty?: string;
  link: string;
  linkText: string;
  orders: ReturnType<typeof useLatestOrders>;
};

const OrdersSection = ({ id, title, lead, empty, link, linkText, orders }: OrdersSectionProps) => {
  const { t } = useTranslation();
  return (
    <section aria-labelledby={id} className={styles.section}>
      <h2 id={id}>{title}</h2>
      {lead && <p className={styles.lead}>{lead}</p>}
      {orders.isPending && <PageLoader label={t('managedOrders.loading')} />}
      {orders.isError && <Alert variant="error">{t('managedOrders.error')}</Alert>}
      {orders.data?.items.length === 0 && <p className={styles.empty}>{empty}</p>}
      {orders.data && orders.data.items.length > 0 && (
        <>
          <ul className={styles.orders}>
            {orders.data.items.map((order) => (
              <li key={order.reservationCode}>
                <OrderRow order={order} />
              </li>
            ))}
          </ul>
          <Link to={link} className={styles.more}>
            {linkText}
          </Link>
        </>
      )}
    </section>
  );
};

const Dashboard = () => {
  const { t } = useTranslation();
  const user = useCurrentUser();
  const latest = useLatestOrders();
  const notCollected = useNotCollectedOrders();
  const delayed = useDelayedOrders();
  const refunds = usePendingRefundOrders();
  const hasTestOrders = [latest, notCollected, delayed, refunds].some((list) =>
    list.data?.items.some((order) => order.isTest),
  );
  usePageTitle(t('staffDashboard.nav'));

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <div>
          <h1>{t('staffDashboard.title', { name: user.data?.fullName.split(' ')[0] })}</h1>
          <p className={styles.lead}>{t('staffDashboard.lead')}</p>
        </div>
        <ButtonLink to={routes.accountDeliver} size="lg" iconStart={<QrCode aria-hidden="true" />}>
          {t('deliverOrder.title')}
        </ButtonLink>
      </header>
      {user.data?.role === 'Manager' && !user.data.pickupPointIds?.length && (
        <Alert variant="warning" title={t('staffDashboard.noPointTitle')}>
          {t('staffDashboard.noPointText')}
        </Alert>
      )}
      <Summary hasTestOrders={hasTestOrders} />
      {/* Casi nunca hay: solo sale cuando falta dinero por devolver. */}
      {refunds.data && refunds.data.items.length > 0 && (
        <OrdersSection
          id="dashboard-refunds"
          title={t('staffDashboard.refundPending')}
          lead={t(
            `staffDashboard.${
              user.data?.role === 'Administrator' ? 'refundPendingLead' : 'refundPendingManagerLead'
            }`,
          )}
          link={routes.accountOrdersPendingRefund}
          linkText={t('staffDashboard.viewRefundPending')}
          orders={refunds}
        />
      )}
      <div className={styles.columns}>
        <OrdersSection
          id="dashboard-not-collected"
          title={t('staffDashboard.notCollected')}
          lead={t('staffDashboard.notCollectedLead')}
          empty={t('staffDashboard.allCollected')}
          link={routes.accountOrdersByStatus('NotCollected')}
          linkText={t('staffDashboard.viewNotCollected')}
          orders={notCollected}
        />
        <OrdersSection
          id="dashboard-delayed"
          title={t('staffDashboard.delayed')}
          lead={t('staffDashboard.delayedLead')}
          empty={t('staffDashboard.noneDelayed')}
          link={routes.accountOrdersByStatus('Delayed')}
          linkText={t('staffDashboard.viewDelayed')}
          orders={delayed}
        />
      </div>
      <OrdersSection
        id="dashboard-latest"
        title={t('staffDashboard.latest')}
        empty={t('staffDashboard.noOrders')}
        link={routes.accountOrders}
        linkText={t('staffDashboard.viewAll')}
        orders={latest}
      />
    </div>
  );
};

/** /account/dashboard: inicio de gestores y administradores, con el resumen de los pedidos. */
export const StaffDashboard = () => (
  <StaffOnly>
    <Dashboard />
  </StaffOnly>
);
