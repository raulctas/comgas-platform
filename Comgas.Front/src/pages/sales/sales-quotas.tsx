import { useState } from 'react';
import { ChevronDown, Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import {
  Badge,
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelItemHead,
  PanelLog,
  PanelPage,
  PanelSection,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import type { SalesQuota, SalesQuotaChange } from 'interfaces/sales';
import { formatDay, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useSalesQuotaChanges, useSalesQuotas } from 'queries/sales';

import { QuotaRow } from './quota-row';
import styles from './sales.module.css';

/** Quién puso cada cupo y cuándo. */
const Changes = () => {
  const { t, i18n } = useTranslation();
  const changes = useSalesQuotaChanges();
  const what = ({ from, to, backOnSaleOn }: SalesQuotaChange) => {
    const change =
      from === null
        ? t('sales.quotas.changes.first', { to })
        : t('sales.quotas.changes.line', { from, to });
    return backOnSaleOn
      ? `${change} · ${t('sales.quotas.backOn', { date: formatDay(backOnSaleOn, i18n.language) })}`
      : change;
  };
  return (
    <PanelSection title={t('sales.quotas.changes.title')}>
      {changes.isError && <Alert variant="error">{t('sales.quotas.changes.error')}</Alert>}
      {changes.data?.length === 0 && (
        <p className={panelStyles.meta}>{t('sales.quotas.changes.empty')}</p>
      )}
      {changes.data && changes.data.length > 0 && (
        <PanelLog
          entries={changes.data.map((change) => ({
            id: change.id,
            at: change.changedAt,
            author: change.authorName,
            text: (
              <>
                <strong>
                  {localized(change.productName, i18n.language)} · {change.pointName}
                </strong>
                : {what(change)}
              </>
            ),
          }))}
        />
      )}
    </PanelSection>
  );
};

/** El único estado por el que se filtra: lo que no se puede comprar. */
const SOLD_OUT = 'soldOut';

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
    <Badge tone={count > 0 ? 'error' : 'success'}>
      {count > 0 ? t('sales.quotas.withoutUnits', { count }) : t('sales.quotas.allOnSale')}
    </Badge>
  );
};

const Quotas = () => {
  const { t } = useTranslation();
  const quotas = useSalesQuotas();
  const [params, setParams] = useSearchParams();
  const [notice, setNotice] = useState<string | null>(null);
  const pointId = params.get('point') ?? '';
  const onlySoldOut = params.get('status') === SOLD_OUT;
  usePageTitle(t('sales.quotas.title'));

  const all = byPoint(quotas.data ?? []);
  const shown = byPoint(
    (quotas.data ?? []).filter(
      (quota) => (!pointId || quota.pointId === pointId) && (!onlySoldOut || !quota.available),
    ),
  );

  /** Cambia lo que se indique y conserva lo demás. */
  const goTo = (next: { status?: string; point?: string }) => {
    const query = new URLSearchParams();
    Object.entries({ status: onlySoldOut ? SOLD_OUT : '', point: pointId, ...next }).forEach(
      ([key, value]) => value && query.set(key, value),
    );
    setParams(query);
  };

  return (
    <PanelPage title={t('sales.quotas.title')} lead={t('sales.quotas.lead')}>
      {quotas.isPending && <PageLoader label={t('sales.quotas.loading')} />}
      {quotas.isError && <Alert variant="error">{t('sales.quotas.error')}</Alert>}
      {quotas.data?.length === 0 && (
        <PanelEmpty icon={<Package />} title={t('sales.quotas.empty')} />
      )}
      {all.length > 0 && (
        <>
          <PanelFilters>
            <SelectField
              label={t('managedOrders.filters.status')}
              placeholder={t('managedOrders.filters.all')}
              value={onlySoldOut ? SOLD_OUT : ''}
              options={[{ value: SOLD_OUT, label: t('sales.quotas.soldOutOnly') }]}
              onChange={({ target }) => goTo({ status: target.value })}
            />
            <SelectField
              label={t('managedOrders.filters.point')}
              placeholder={t('managedOrders.filters.allPoints')}
              value={pointId}
              options={all.map(([{ pointId: value, pointName: label }]) => ({ value, label }))}
              onChange={({ target }) => goTo({ point: target.value })}
            />
          </PanelFilters>
          {notice && <Alert variant="success">{notice}</Alert>}
          {shown.length === 0 ? (
            <PanelEmpty
              icon={<Package />}
              title={t('sales.quotas.noneFound')}
              onClear={() => goTo({ status: '', point: '' })}
            />
          ) : (
            <PanelCount>{t('managedPoints.count', { count: shown.length })}</PanelCount>
          )}
          <ul className={panelStyles.list}>
            {shown.map((items) => (
              <li key={items[0].pointId} className={panelStyles.item}>
                <details open={shown.length === 1 || onlySoldOut}>
                  <summary className={styles.summary}>
                    <PanelItemHead
                      title={items[0].pointName}
                      details={
                        <span>
                          {items[0].provinceName}
                          {!items[0].isPointActive && ` · ${t('sales.quotas.closed')}`}
                        </span>
                      }
                      aside={<PointStatus quotas={items} />}
                    />
                    <ChevronDown aria-hidden="true" className={styles.chevron} />
                  </summary>
                  <ul className={styles.quotas}>
                    {items.map((quota) => (
                      <QuotaRow key={quota.productId} quota={quota} onSaved={setNotice} />
                    ))}
                  </ul>
                </details>
              </li>
            ))}
          </ul>
          <Changes />
        </>
      )}
    </PanelPage>
  );
};

/** /account/quotas: cuánto se puede vender en cada punto (dirección y administradores). */
export const SalesQuotas = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <Quotas />
  </StaffOnly>
);
