import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { DateRangeFields } from 'components/date-range-fields';
import { PageLoader } from 'components/page-loader';
import {
  PanelFilters,
  PanelPage,
  PanelSection,
  PanelStat,
  PanelStats,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { useDateRange } from 'hooks/use-date-range';
import { usePageTitle } from 'hooks/use-page-title';
import type { SalesFigures, SalesStatistics as Statistics } from 'interfaces/sales';
import { addDays, type DateRange, mondayOf } from 'libs/date-range';
import {
  capitalize,
  formatMoney,
  formatMonth,
  formatShortDay,
  localized,
  todayInCuba,
} from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useOrderPickupPoints } from 'queries/managed-orders';
import { useSalesStatistics } from 'queries/sales';

import styles from './sales.module.css';

const METRICS = ['amount', 'orders', 'units'] as const;
type Metric = (typeof METRICS)[number];

/** Las últimas 12 semanas, con la actual. */
const defaultRange = (): DateRange => {
  const to = todayInCuba();
  return { from: addDays(mondayOf(to), -11 * 7), to };
};

const valueOf = (figures: SalesFigures, metric: Metric) =>
  metric === 'amount' ? figures.amount.amount : figures[metric];

/** Una barra de la misma longitud relativa que su valor; el número va al lado, en texto. */
const Bar = ({ value, max }: { value: number; max: number }) => (
  <span className={styles.track} aria-hidden="true">
    {value > 0 && <span className={styles.bar} style={{ width: `${(value / max) * 100}%` }} />}
  </span>
);

const Totals = ({ total, previous }: Pick<Statistics, 'total' | 'previous'>) => {
  const { t, i18n } = useTranslation();
  const format = (figures: SalesFigures, metric: Metric) =>
    metric === 'amount'
      ? formatMoney(figures.amount, i18n.language)
      : figures[metric].toLocaleString(i18n.language);
  const percent = new Intl.NumberFormat(i18n.language, {
    style: 'percent',
    signDisplay: 'exceptZero',
    maximumFractionDigits: 0,
  });
  return (
    <PanelStats>
      {METRICS.map((metric) => {
        const before = valueOf(previous, metric);
        return (
          <PanelStat
            key={metric}
            label={t(`sales.statistics.metrics.${metric}`)}
            value={format(total, metric)}
            detail={
              before > 0
                ? t('sales.statistics.change', {
                    percent: percent.format(valueOf(total, metric) / before - 1),
                    before: format(previous, metric),
                  })
                : t('sales.statistics.noPrevious')
            }
          />
        );
      })}
    </PanelStats>
  );
};

const Evolution = ({
  periods,
  unit,
  metric,
  isCurrent,
}: Pick<Statistics, 'periods' | 'unit'> & {
  metric: Metric;
  /** Si llega hasta hoy: el último está a medias. */
  isCurrent: boolean;
}) => {
  const { t, i18n } = useTranslation();
  const max = Math.max(...periods.map(({ figures }) => valueOf(figures, metric)));
  const nameOf = (startsOn: string) => {
    if (unit === 'Month') return capitalize(formatMonth(startsOn, i18n.language), i18n.language);
    const date = formatShortDay(startsOn, i18n.language);
    return unit === 'Week' ? t('sales.statistics.weekOf', { date }) : date;
  };
  return (
    <table className={panelStyles.table}>
      <thead>
        <tr>
          <th scope="col">{t(`sales.statistics.units.${unit}`)}</th>
          {METRICS.map((item) => (
            <th key={item} scope="col">
              {t(`sales.statistics.metrics.${item}`)}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {periods.map(({ startsOn, figures }, index) => (
          <tr key={startsOn}>
            <th scope="row">
              {nameOf(startsOn)}
              {isCurrent && index === periods.length - 1 && ` (${t('sales.statistics.current')})`}
              <Bar value={valueOf(figures, metric)} max={max} />
            </th>
            <td>{formatMoney(figures.amount, i18n.language)}</td>
            <td>{figures.orders.toLocaleString(i18n.language)}</td>
            <td>{figures.units.toLocaleString(i18n.language)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
};

const Products = ({ products }: Pick<Statistics, 'products'>) => {
  const { t, i18n } = useTranslation();
  const max = Math.max(...products.map(({ quantity }) => quantity));
  return (
    <table className={panelStyles.table}>
      <thead>
        <tr>
          <th scope="col">{t('sales.statistics.product')}</th>
          <th scope="col">{t('sales.statistics.metrics.units')}</th>
          <th scope="col">{t('sales.statistics.before')}</th>
        </tr>
      </thead>
      <tbody>
        {products.map(({ productId, name, quantity, previous }) => (
          <tr key={productId}>
            <th scope="row">
              {localized(name, i18n.language)}
              <Bar value={quantity} max={max} />
            </th>
            <td>{quantity.toLocaleString(i18n.language)}</td>
            <td>{previous.toLocaleString(i18n.language)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
};

const StatisticsPage = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const [metric, setMetric] = useState<Metric>('amount');
  const points = useOrderPickupPoints();
  const range = useDateRange(defaultRange());
  const pointId = params.get('point') ?? '';
  const { data, isPending, isError } = useSalesStatistics(range, pointId);
  usePageTitle(t('sales.statistics.title'));

  const goTo = (next: Partial<DateRange> & { point?: string }) => {
    const query = new URLSearchParams();
    Object.entries({ ...range, point: pointId, ...next }).forEach(
      ([key, value]) => value && query.set(key, value),
    );
    setParams(query, { replace: true });
  };

  return (
    <PanelPage title={t('sales.statistics.title')} lead={t('sales.points.lead')}>
      <PanelFilters>
        <SelectField
          label={t('managedOrders.filters.point')}
          placeholder={t('managedOrders.filters.allPoints')}
          value={pointId}
          options={(points.data ?? []).map((point) => ({
            value: point.pickupPointId,
            label: point.name,
          }))}
          onChange={({ target }) => goTo({ point: target.value })}
        />
        <DateRangeFields value={range} onChange={goTo} />
      </PanelFilters>
      {isPending && <PageLoader label={t('sales.statistics.loading')} />}
      {isError && <Alert variant="error">{t('sales.statistics.error')}</Alert>}
      {data && (
        <>
          <Totals total={data.total} previous={data.previous} />
          <p className={panelStyles.meta}>{t('sales.statistics.comparison')}</p>
          <PanelSection
            title={t('sales.statistics.evolution')}
            control={
              <SelectField
                label={t('sales.statistics.bars')}
                value={metric}
                options={METRICS.map((value) => ({
                  value,
                  label: t(`sales.statistics.metrics.${value}`),
                }))}
                onChange={({ target }) => setMetric(target.value as Metric)}
              />
            }
          >
            <Evolution
              periods={data.periods}
              unit={data.unit}
              metric={metric}
              isCurrent={range.to === todayInCuba()}
            />
          </PanelSection>
          <PanelSection title={t('sales.statistics.byProduct')}>
            {data.products.length > 0 ? (
              <Products products={data.products} />
            ) : (
              <p className={panelStyles.meta}>{t('sales.points.empty')}</p>
            )}
          </PanelSection>
        </>
      )}
    </PanelPage>
  );
};

/** /account/sales/statistics: la evolución de las ventas, por punto (dirección y administradores). */
export const SalesStatistics = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <StatisticsPage />
  </StaffOnly>
);
