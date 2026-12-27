import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { CheckboxField } from 'components/checkbox-field';
import { PageLoader } from 'components/page-loader';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import type { SalesQuota, SalesQuotaChange } from 'interfaces/sales';
import { formatDateTime, formatDay, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useSalesQuotaChanges, useSalesQuotas } from 'queries/sales';

import { QuotaRow } from './quota-row';
import styles from './sales.module.css';

const ChangeLine = ({ change }: { change: SalesQuotaChange }) => {
  const { t, i18n } = useTranslation();
  const { from, to, backOnSaleOn } = change;
  return (
    <li>
      <strong>
        {localized(change.productName, i18n.language)} · {change.pointName}
      </strong>
      :{' '}
      {from === null
        ? t('sales.quotas.changes.first', { to })
        : t('sales.quotas.changes.line', { from, to })}
      {backOnSaleOn &&
        ` · ${t('sales.quotas.backOn', { date: formatDay(backOnSaleOn, i18n.language) })}`}
      <br />
      <span className={styles.muted}>
        {formatDateTime(change.changedAt, i18n.language)}
        {change.authorName && ` · ${change.authorName}`}
      </span>
    </li>
  );
};

/** Quién puso cada cupo y cuándo. */
const Changes = () => {
  const { t } = useTranslation();
  const changes = useSalesQuotaChanges();
  return (
    <section className={styles.section} aria-labelledby="quota-changes">
      <h2 id="quota-changes">{t('sales.quotas.changes.title')}</h2>
      {changes.isError && <Alert variant="error">{t('sales.quotas.changes.error')}</Alert>}
      {changes.data?.length === 0 && <p>{t('sales.quotas.changes.empty')}</p>}
      {changes.data && changes.data.length > 0 && (
        <ul className={styles.list}>
          {changes.data.map((change) => (
            <ChangeLine key={change.id} change={change} />
          ))}
        </ul>
      )}
    </section>
  );
};

/** Los cupos de cada punto, en el orden de la API. */
const byPoint = (quotas: SalesQuota[]) => {
  const points = new Map<string, SalesQuota[]>();
  quotas.forEach((quota) => {
    points.set(quota.pointId, [...(points.get(quota.pointId) ?? []), quota]);
  });
  return [...points.values()];
};

/** Si hay algo que no se puede comprar, sin abrir el punto. */
const PointStatus = ({ quotas }: { quotas: SalesQuota[] }) => {
  const { t } = useTranslation();
  const count = quotas.filter(({ available }) => !available).length;
  return (
    <span className={count > 0 ? styles.warning : styles.muted}>
      {count > 0 ? t('sales.quotas.withoutUnits', { count }) : t('sales.quotas.allOnSale')}
    </span>
  );
};

const Quotas = () => {
  const { t } = useTranslation();
  const quotas = useSalesQuotas();
  const [params, setParams] = useSearchParams();
  const [onlySoldOut, setOnlySoldOut] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const pointId = params.get('point') ?? '';
  usePageTitle(t('sales.quotas.title'));

  const all = byPoint(quotas.data ?? []);
  const shown = byPoint(
    (quotas.data ?? []).filter(
      (quota) => (!pointId || quota.pointId === pointId) && (!onlySoldOut || !quota.available),
    ),
  );

  return (
    <div className={styles.page}>
      <h1>{t('sales.quotas.title')}</h1>
      <p className={styles.muted}>{t('sales.quotas.lead')}</p>
      {quotas.isPending && <PageLoader label={t('sales.quotas.loading')} />}
      {quotas.isError && <Alert variant="error">{t('sales.quotas.error')}</Alert>}
      {quotas.data?.length === 0 && <p>{t('sales.quotas.empty')}</p>}
      {all.length > 0 && (
        <>
          <div className={styles.filters}>
            <SelectField
              label={t('sales.quotas.point')}
              placeholder={t('sales.quotas.allPoints')}
              value={pointId}
              options={all.map(([{ pointId: value, pointName: label }]) => ({ value, label }))}
              onChange={({ target }) => setParams(target.value ? { point: target.value } : {})}
            />
            <CheckboxField
              label={t('sales.quotas.soldOutOnly')}
              checked={onlySoldOut}
              onChange={({ target }) => setOnlySoldOut(target.checked)}
            />
          </div>
          {notice && <Alert variant="success">{notice}</Alert>}
          {shown.length === 0 && <p>{t('sales.quotas.noneFound')}</p>}
          {shown.map((items) => (
            <section
              key={items[0].pointId}
              className={styles.point}
              aria-labelledby={`point-${items[0].pointId}`}
            >
              <details open={shown.length === 1 || onlySoldOut}>
                <summary className={styles.summary}>
                  <h2 id={`point-${items[0].pointId}`}>{items[0].pointName}</h2>
                  <span className={styles.muted}>
                    {items[0].provinceName}
                    {!items[0].isPointActive && ` · ${t('sales.quotas.closed')}`}
                  </span>
                  <PointStatus quotas={items} />
                </summary>
                <ul className={styles.list}>
                  {items.map((quota) => (
                    <QuotaRow key={quota.productId} quota={quota} onSaved={setNotice} />
                  ))}
                </ul>
              </details>
            </section>
          ))}
          <Changes />
        </>
      )}
    </div>
  );
};

/** /account/quotas: cuánto se puede vender en cada punto (dirección y administradores). */
export const SalesQuotas = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <Quotas />
  </StaffOnly>
);
