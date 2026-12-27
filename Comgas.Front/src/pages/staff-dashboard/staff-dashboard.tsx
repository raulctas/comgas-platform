import { QrCode } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PanelPage } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import {
  useDelayedOrders,
  useLatestOrders,
  useNotCollectedOrders,
  usePendingRefundOrders,
} from 'queries/managed-orders';

import { DirectorDashboard } from './director-dashboard';
import { OrdersSection, Summary } from './order-sections';
import styles from './staff-dashboard.module.css';

const OrdersDashboard = () => {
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
    <PanelPage
      title={t('staffDashboard.title', { name: user.data?.fullName.split(' ')[0] })}
      lead={t('staffDashboard.lead')}
      action={
        <ButtonLink to={routes.accountDeliver} iconStart={<QrCode aria-hidden="true" />}>
          {t('deliverOrder.title')}
        </ButtonLink>
      }
    >
      {user.data?.role === 'Manager' && !user.data.pickupPointIds?.length && (
        <Alert variant="warning" title={t('staffDashboard.noPointTitle')}>
          {t('staffDashboard.noPointText')}
        </Alert>
      )}
      <Summary hasTestOrders={hasTestOrders} />
      {/* Casi nunca hay: solo sale cuando falta dinero por devolver. */}
      {refunds.data && refunds.data.items.length > 0 && (
        <OrdersSection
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
          title={t('staffDashboard.notCollected')}
          lead={t('staffDashboard.notCollectedLead')}
          empty={t('staffDashboard.allCollected')}
          link={routes.accountOrdersByStatus('NotCollected')}
          linkText={t('staffDashboard.viewNotCollected')}
          orders={notCollected}
        />
        <OrdersSection
          title={t('staffDashboard.delayed')}
          lead={t('staffDashboard.delayedLead')}
          empty={t('staffDashboard.noneDelayed')}
          link={routes.accountOrdersByStatus('Delayed')}
          linkText={t('staffDashboard.viewDelayed')}
          orders={delayed}
        />
      </div>
      <OrdersSection
        title={t('staffDashboard.latest')}
        empty={t('staffDashboard.noOrders')}
        link={routes.accountOrders}
        linkText={t('staffDashboard.viewAll')}
        orders={latest}
      />
    </PanelPage>
  );
};

const Dashboard = () =>
  useCurrentUser().data?.role === 'AdministrativeDirector' ? (
    <DirectorDashboard />
  ) : (
    <OrdersDashboard />
  );

/**
 * /account/dashboard: el inicio del equipo. Gestores y administradores ven cómo van los pedidos; la
 * dirección, primero las ventas y lo que necesita cupo.
 */
export const StaffDashboard = () => (
  <StaffOnly roles={['Manager', 'Administrator', 'AdministrativeDirector']}>
    <Dashboard />
  </StaffOnly>
);
