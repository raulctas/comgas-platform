import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { PanelPage, PanelSection, PanelStat, PanelStats, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { SalesQuota } from 'interfaces/sales';
import { lastDays } from 'libs/date-range';
import { formatMoney, localized } from 'libs/format';
import { useCurrentUser } from 'queries/accounts';
import { useLatestOrders } from 'queries/managed-orders';
import { usePointSales, useSalesQuotas } from 'queries/sales';

import { OrdersSection, Summary } from './order-sections';
import styles from './staff-dashboard.module.css';

/** Cuántos puntos salen en cada lista; el resto, en su página. */
const MAX_POINTS = 5;

/** Lo vendido en los últimos días, en todos los puntos. */
const SalesCard = ({ days }: { days: 7 | 30 }) => {
  const { t, i18n } = useTranslation();
  const range = lastDays(days);
  const sales = usePointSales(range);
  const total = sales.data?.reduce((sum, { amount }) => sum + amount.amount, 0) ?? 0;
  const orders = sales.data?.reduce((sum, item) => sum + item.orders, 0) ?? 0;
  return (
    <PanelStat
      to={routes.accountSalesBetween(range.from, range.to)}
      label={t(`sales.points.periods.${days}`)}
      value={sales.data ? formatMoney({ amount: total, currency: 'USD' }, i18n.language) : '…'}
      detail={sales.data && t('sales.points.orders', { count: orders })}
    />
  );
};

const Sales = () => {
  const { t, i18n } = useTranslation();
  const sales = usePointSales(lastDays(30));
  return (
    <PanelSection title={t('directorDashboard.sales')}>
      {sales.isError ? (
        <Alert variant="error">{t('sales.points.error')}</Alert>
      ) : (
        <>
          <PanelStats isPair>
            <SalesCard days={7} />
            <SalesCard days={30} />
          </PanelStats>
          {sales.data && sales.data.length > 0 && (
            <>
              <h3>{t('directorDashboard.topPoints')}</h3>
              <table className={panelStyles.table}>
                <thead>
                  <tr>
                    <th scope="col">{t('managedOrders.filters.point')}</th>
                    <th scope="col">{t('sales.statistics.metrics.amount')}</th>
                  </tr>
                </thead>
                <tbody>
                  {sales.data.slice(0, MAX_POINTS).map(({ pointId, pointName, amount }) => (
                    <tr key={pointId}>
                      <th scope="row">{pointName}</th>
                      <td>{formatMoney(amount, i18n.language)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </>
          )}
          <Link to={routes.accountSales} className={styles.more}>
            {t('directorDashboard.viewSales')}
          </Link>
        </>
      )}
    </PanelSection>
  );
};

/** Los puntos abiertos donde falta algo, con lo que falta. */
const withoutUnits = (quotas: SalesQuota[]) => {
  const points = new Map<string, SalesQuota[]>();
  quotas
    .filter(({ isPointActive, available }) => isPointActive && !available)
    .forEach((quota) => {
      points.set(quota.pointId, [...(points.get(quota.pointId) ?? []), quota]);
    });
  return [...points.values()];
};

const Quotas = () => {
  const { t, i18n } = useTranslation();
  const quotas = useSalesQuotas();
  const points = withoutUnits(quotas.data ?? []);
  return (
    <PanelSection title={t('directorDashboard.quotas')}>
      {quotas.isPending && <PageLoader label={t('sales.quotas.loading')} />}
      {quotas.isError && <Alert variant="error">{t('sales.quotas.error')}</Alert>}
      {quotas.data && (
        <p className={panelStyles.meta}>
          {t(points.length > 0 ? 'directorDashboard.quotasLead' : 'directorDashboard.allOnSale')}
        </p>
      )}
      {points.length > 0 && (
        <table className={panelStyles.table}>
          <thead>
            <tr>
              <th scope="col">{t('managedOrders.filters.point')}</th>
              <th scope="col">{t('sales.quotas.soldOutOnly')}</th>
            </tr>
          </thead>
          <tbody>
            {points.slice(0, MAX_POINTS).map((missing) => (
              <tr key={missing[0].pointId}>
                <th scope="row">
                  <Link to={routes.accountQuotasOfPoint(missing[0].pointId)}>
                    {missing[0].pointName}
                  </Link>
                </th>
                <td>
                  {new Intl.ListFormat(i18n.language).format(
                    missing.map(({ productName }) => localized(productName, i18n.language)),
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <Link to={routes.accountQuotas} className={styles.more}>
        {points.length > MAX_POINTS
          ? t('directorDashboard.viewMoreQuotas', { count: points.length - MAX_POINTS })
          : t('directorDashboard.viewQuotas')}
      </Link>
    </PanelSection>
  );
};

/** Inicio de la dirección: ventas, lo que necesita cupo y, para consultar, cómo van los pedidos. */
export const DirectorDashboard = () => {
  const { t } = useTranslation();
  const user = useCurrentUser();
  const latest = useLatestOrders();
  usePageTitle(t('staffDashboard.nav'));

  return (
    <PanelPage
      title={t('staffDashboard.title', { name: user.data?.fullName.split(' ')[0] })}
      lead={t('directorDashboard.lead')}
      action={
        <ButtonLink to={routes.accountQuotas}>{t('directorDashboard.changeQuotas')}</ButtonLink>
      }
    >
      <div className={styles.columns}>
        <Sales />
        <Quotas />
      </div>
      <Summary hasTestOrders={latest.data?.items.some(({ isTest }) => isTest) ?? false} />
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
