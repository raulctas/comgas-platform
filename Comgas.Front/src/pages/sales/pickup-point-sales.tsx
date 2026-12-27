import { ChartColumn } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import {
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelItem,
  PanelPage,
  PanelStat,
  PanelStats,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { PointSales } from 'interfaces/sales';
import { formatMoney, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { usePointSales } from 'queries/sales';

const PERIODS = ['7', '30', 'all'];
const DEFAULT_PERIOD = '30';

const PointRow = ({ sales }: { sales: PointSales }) => {
  const { t, i18n } = useTranslation();
  const point = sales.pointName;
  return (
    <PanelItem
      title={point}
      details={
        <>
          <span>{sales.provinceName}</span>
          <span className={panelStyles.meta}>
            {sales.products
              .map(({ name, quantity }) => `${quantity} × ${localized(name, i18n.language)}`)
              .join(' · ')}
          </span>
        </>
      }
      aside={
        <>
          <span className={panelStyles.total}>{formatMoney(sales.amount, i18n.language)}</span>
          <span className={panelStyles.meta}>
            {t('sales.points.orders', { count: sales.orders })}
          </span>
        </>
      }
    >
      <div className={panelStyles.actions}>
        <ButtonLink
          variant="outline"
          to={routes.accountOrdersOfPoint(sales.pointId, true)}
          aria-label={t('sales.points.openOrdersOf', { point })}
        >
          {t('sales.points.openOrders')}
        </ButtonLink>
        <ButtonLink
          variant="ghost"
          to={routes.accountOrdersOfPoint(sales.pointId, false)}
          aria-label={t('sales.points.historyOf', { point })}
        >
          {t('sales.points.history')}
        </ButtonLink>
        <ButtonLink
          variant="ghost"
          to={routes.accountSalesStatisticsOfPoint(sales.pointId)}
          aria-label={t('sales.points.statisticsOf', { point })}
        >
          {t('sales.points.statistics')}
        </ButtonLink>
      </div>
    </PanelItem>
  );
};

const Sales = () => {
  const { t, i18n } = useTranslation();
  const [params, setParams] = useSearchParams();
  const period = PERIODS.find((value) => value === params.get('period')) ?? DEFAULT_PERIOD;
  const sales = usePointSales(period === 'all' ? undefined : Number(period));
  usePageTitle(t('sales.points.title'));

  const items = sales.data ?? [];
  const sum = (of: (item: PointSales) => number) =>
    items.reduce((total, item) => total + of(item), 0);

  return (
    <PanelPage title={t('sales.points.title')} lead={t('sales.points.lead')}>
      <PanelFilters>
        <SelectField
          label={t('sales.points.period')}
          value={period}
          options={PERIODS.map((value) => ({ value, label: t(`sales.points.periods.${value}`) }))}
          onChange={({ target }) => setParams({ period: target.value })}
        />
      </PanelFilters>
      {sales.isPending && <PageLoader label={t('sales.points.loading')} />}
      {sales.isError && <Alert variant="error">{t('sales.points.error')}</Alert>}
      {sales.data?.length === 0 && (
        <PanelEmpty icon={<ChartColumn />} title={t('sales.points.empty')} />
      )}
      {items.length > 0 && (
        <>
          <PanelStats>
            <PanelStat
              label={t('sales.statistics.metrics.amount')}
              value={formatMoney(
                { amount: sum(({ amount }) => amount.amount), currency: items[0].amount.currency },
                i18n.language,
              )}
            />
            <PanelStat
              label={t('sales.statistics.metrics.orders')}
              value={sum(({ orders }) => orders).toLocaleString(i18n.language)}
            />
            <PanelStat
              label={t('sales.statistics.metrics.units')}
              value={sum(({ products }) =>
                products.reduce((total, { quantity }) => total + quantity, 0),
              ).toLocaleString(i18n.language)}
            />
          </PanelStats>
          <PanelCount>{t('managedPoints.count', { count: items.length })}</PanelCount>
          <ul className={panelStyles.list}>
            {items.map((item) => (
              <PointRow key={item.pointId} sales={item} />
            ))}
          </ul>
        </>
      )}
    </PanelPage>
  );
};

/** /account/sales: lo vendido en cada punto, con sus pedidos (dirección y administradores). */
export const PickupPointSales = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <Sales />
  </StaffOnly>
);
