import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { SelectField } from 'components/select-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { PointSales } from 'interfaces/sales';
import { formatMoney, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { usePointSales } from 'queries/sales';

import styles from './sales.module.css';

const PERIODS = ['7', '30', 'all'];

const PointRow = ({ sales }: { sales: PointSales }) => {
  const { t, i18n } = useTranslation();
  const point = sales.pointName;
  return (
    <section className={styles.point} aria-labelledby={`sales-${sales.pointId}`}>
      <h2 id={`sales-${sales.pointId}`}>{point}</h2>
      <p className={styles.muted}>{sales.provinceName}</p>
      <p>
        <strong className={styles.amount}>{formatMoney(sales.amount, i18n.language)}</strong> ·{' '}
        {t('sales.points.orders', { count: sales.orders })}
      </p>
      <ul className={styles.products}>
        {sales.products.map(({ productId, name, quantity }) => (
          <li key={productId}>
            {localized(name, i18n.language)} × {quantity}
          </li>
        ))}
      </ul>
      <p className={styles.links}>
        <Link
          to={routes.accountOrdersOfPoint(sales.pointId, true)}
          aria-label={t('sales.points.openOrdersOf', { point })}
        >
          {t('sales.points.openOrders')}
        </Link>
        <Link
          to={routes.accountOrdersOfPoint(sales.pointId, false)}
          aria-label={t('sales.points.historyOf', { point })}
        >
          {t('sales.points.history')}
        </Link>
        <Link
          to={routes.accountSalesStatisticsOfPoint(sales.pointId)}
          aria-label={t('sales.points.statisticsOf', { point })}
        >
          {t('sales.points.statistics')}
        </Link>
      </p>
    </section>
  );
};

const Sales = () => {
  const { t, i18n } = useTranslation();
  const [period, setPeriod] = useState('30');
  const sales = usePointSales(period === 'all' ? undefined : Number(period));
  usePageTitle(t('sales.points.title'));

  const items = sales.data ?? [];
  const sum = (of: (item: PointSales) => number) =>
    items.reduce((total, item) => total + of(item), 0);

  return (
    <div className={styles.page}>
      <h1>{t('sales.points.title')}</h1>
      <p className={styles.muted}>{t('sales.points.lead')}</p>
      <div className={styles.filters}>
        <SelectField
          label={t('sales.points.period')}
          value={period}
          options={PERIODS.map((value) => ({ value, label: t(`sales.points.periods.${value}`) }))}
          onChange={({ target }) => setPeriod(target.value)}
        />
      </div>
      {sales.isPending && <PageLoader label={t('sales.points.loading')} />}
      {sales.isError && <Alert variant="error">{t('sales.points.error')}</Alert>}
      {sales.data?.length === 0 && <p>{t('sales.points.empty')}</p>}
      {items.length > 0 && (
        <>
          <p role="status">
            {t('sales.points.total')}:{' '}
            <strong className={styles.amount}>
              {formatMoney(
                { amount: sum(({ amount }) => amount.amount), currency: items[0].amount.currency },
                i18n.language,
              )}
            </strong>{' '}
            · {t('sales.points.orders', { count: sum(({ orders }) => orders) })}
          </p>
          {items.map((item) => (
            <PointRow key={item.pointId} sales={item} />
          ))}
        </>
      )}
    </div>
  );
};

/** /account/sales: lo vendido en cada punto, con sus pedidos (dirección y administradores). */
export const PickupPointSales = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <Sales />
  </StaffOnly>
);
