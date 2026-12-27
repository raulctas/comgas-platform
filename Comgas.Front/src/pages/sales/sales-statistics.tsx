import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import type {
  SalesFigures,
  SalesPeriodUnit,
  SalesStatistics as Statistics,
} from 'interfaces/sales';
import { capitalize, formatMoney, formatMonth, formatShortDay, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useOrderPickupPoints } from 'queries/managed-orders';
import { useSalesStatistics } from 'queries/sales';

import styles from './sales.module.css';

const PERIODS: Record<string, { unit: SalesPeriodUnit; count: number }> = {
  '4w': { unit: 'Week', count: 4 },
  '12w': { unit: 'Week', count: 12 },
  '6m': { unit: 'Month', count: 6 },
  '12m': { unit: 'Month', count: 12 },
};
const DEFAULT_PERIOD = '12w';

const METRICS = ['amount', 'orders', 'units'] as const;
type Metric = (typeof METRICS)[number];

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
    <dl className={styles.totals}>
      {METRICS.map((metric) => {
        const before = valueOf(previous, metric);
        return (
          <div key={metric}>
            <dt>{t(`sales.statistics.metrics.${metric}`)}</dt>
            <dd className={styles.total}>{format(total, metric)}</dd>
            <dd className={styles.muted}>
              {before > 0
                ? t('sales.statistics.change', {
                    percent: percent.format(valueOf(total, metric) / before - 1),
                    before: format(previous, metric),
                  })
                : t('sales.statistics.noPrevious')}
            </dd>
          </div>
        );
      })}
    </dl>
  );
};

const Evolution = ({
  periods,
  unit,
  metric,
}: Pick<Statistics, 'periods'> & { unit: SalesPeriodUnit; metric: Metric }) => {
  const { t, i18n } = useTranslation();
  const max = Math.max(...periods.map(({ figures }) => valueOf(figures, metric)));
  return (
    <table className={styles.table}>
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
              {unit === 'Week'
                ? t('sales.statistics.weekOf', { date: formatShortDay(startsOn, i18n.language) })
                : capitalize(formatMonth(startsOn, i18n.language), i18n.language)}
              {index === periods.length - 1 && ` (${t('sales.statistics.current')})`}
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
    <table className={styles.table}>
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
  const requested = params.get('period') ?? '';
  const period = requested in PERIODS ? requested : DEFAULT_PERIOD;
  const pointId = params.get('point') ?? '';
  const { unit, count } = PERIODS[period];
  const { data, isPending, isError } = useSalesStatistics(unit, count, pointId);
  usePageTitle(t('sales.statistics.title'));

  const goTo = (next: { period?: string; point?: string }) => {
    const query = new URLSearchParams();
    Object.entries({ period, point: pointId, ...next }).forEach(
      ([key, value]) => value && query.set(key, value),
    );
    setParams(query, { replace: true });
  };

  return (
    <div className={styles.page}>
      <h1>{t('sales.statistics.title')}</h1>
      <p className={styles.muted}>{t('sales.points.lead')}</p>
      <div className={styles.filters}>
        <SelectField
          label={t('sales.points.period')}
          value={period}
          options={Object.keys(PERIODS).map((value) => ({
            value,
            label: t(`sales.statistics.periods.${value}`),
          }))}
          onChange={({ target }) => goTo({ period: target.value })}
        />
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
      </div>
      {isPending && <PageLoader label={t('sales.statistics.loading')} />}
      {isError && <Alert variant="error">{t('sales.statistics.error')}</Alert>}
      {data && (
        <>
          <section aria-label={t('sales.points.total')}>
            <Totals total={data.total} previous={data.previous} />
            <p className={styles.muted}>{t('sales.statistics.comparison')}</p>
          </section>
          <section aria-labelledby="sales-evolution" className={styles.point}>
            <div className={styles.filters}>
              <h2 id="sales-evolution">{t('sales.statistics.evolution')}</h2>
              <SelectField
                label={t('sales.statistics.bars')}
                value={metric}
                options={METRICS.map((value) => ({
                  value,
                  label: t(`sales.statistics.metrics.${value}`),
                }))}
                onChange={({ target }) => setMetric(target.value as Metric)}
              />
            </div>
            <Evolution periods={data.periods} unit={unit} metric={metric} />
          </section>
          <section aria-labelledby="sales-products" className={styles.point}>
            <h2 id="sales-products">{t('sales.statistics.byProduct')}</h2>
            {data.products.length > 0 ? (
              <Products products={data.products} />
            ) : (
              <p>{t('sales.points.empty')}</p>
            )}
          </section>
        </>
      )}
    </div>
  );
};

/** /account/sales/statistics: la evolución de las ventas, por punto (dirección y administradores). */
export const SalesStatistics = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <StatisticsPage />
  </StaffOnly>
);
