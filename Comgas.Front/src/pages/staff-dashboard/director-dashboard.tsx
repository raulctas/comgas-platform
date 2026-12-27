import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { SalesQuota } from 'interfaces/sales';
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
  const sales = usePointSales(days);
  const total = sales.data?.reduce((sum, { amount }) => sum + amount.amount, 0) ?? 0;
  const orders = sales.data?.reduce((sum, item) => sum + item.orders, 0) ?? 0;
  return (
    <Link to={routes.accountSales} className={styles.card}>
      <span>{t(`sales.points.periods.${days}`)}</span>
      <span className={styles.value}>
        {sales.data ? formatMoney({ amount: total, currency: 'USD' }, i18n.language) : '…'}
      </span>
      {sales.data && <span>{t('sales.points.orders', { count: orders })}</span>}
    </Link>
  );
};

const Sales = () => {
  const { t, i18n } = useTranslation();
  const sales = usePointSales(30);
  return (
    <section aria-labelledby="director-sales" className={styles.section}>
      <h2 id="director-sales">{t('directorDashboard.sales')}</h2>
      {sales.isError ? (
        <Alert variant="error">{t('sales.points.error')}</Alert>
      ) : (
        <>
          <ul className={styles.pair}>
            <li>
              <SalesCard days={7} />
            </li>
            <li>
              <SalesCard days={30} />
            </li>
          </ul>
          {sales.data && sales.data.length > 0 && (
            <>
              <h3>{t('directorDashboard.topPoints')}</h3>
              <ul className={styles.points}>
                {sales.data.slice(0, MAX_POINTS).map(({ pointId, pointName, amount }) => (
                  <li key={pointId}>
                    <span>{pointName}</span>
                    <strong>{formatMoney(amount, i18n.language)}</strong>
                  </li>
                ))}
              </ul>
            </>
          )}
          <Link to={routes.accountSales} className={styles.more}>
            {t('directorDashboard.viewSales')}
          </Link>
        </>
      )}
    </section>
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
    <section aria-labelledby="director-quotas" className={styles.section}>
      <h2 id="director-quotas">{t('directorDashboard.quotas')}</h2>
      {quotas.isPending && <PageLoader label={t('sales.quotas.loading')} />}
      {quotas.isError && <Alert variant="error">{t('sales.quotas.error')}</Alert>}
      {quotas.data && (
        <p className={styles.lead}>
          {t(points.length > 0 ? 'directorDashboard.quotasLead' : 'directorDashboard.allOnSale')}
        </p>
      )}
      {points.length > 0 && (
        <ul className={styles.points}>
          {points.slice(0, MAX_POINTS).map((missing) => (
            <li key={missing[0].pointId}>
              <span>
                <Link to={routes.accountQuotasOfPoint(missing[0].pointId)}>
                  {missing[0].pointName}
                </Link>
                <span className={styles.missing}>
                  {new Intl.ListFormat(i18n.language).format(
                    missing.map(({ productName }) => localized(productName, i18n.language)),
                  )}
                </span>
              </span>
            </li>
          ))}
        </ul>
      )}
      <Link to={routes.accountQuotas} className={styles.more}>
        {points.length > MAX_POINTS
          ? t('directorDashboard.viewMoreQuotas', { count: points.length - MAX_POINTS })
          : t('directorDashboard.viewQuotas')}
      </Link>
    </section>
  );
};

/** Inicio de la dirección: ventas, lo que necesita cupo y, para consultar, cómo van los pedidos. */
export const DirectorDashboard = () => {
  const { t } = useTranslation();
  const user = useCurrentUser();
  const latest = useLatestOrders();
  usePageTitle(t('staffDashboard.nav'));

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <div>
          <h1>{t('staffDashboard.title', { name: user.data?.fullName.split(' ')[0] })}</h1>
          <p className={styles.lead}>{t('directorDashboard.lead')}</p>
        </div>
        <ButtonLink to={routes.accountQuotas} size="lg">
          {t('directorDashboard.changeQuotas')}
        </ButtonLink>
      </header>
      <div className={styles.columns}>
        <Sales />
        <Quotas />
      </div>
      <Summary hasTestOrders={latest.data?.items.some(({ isTest }) => isTest) ?? false} />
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
