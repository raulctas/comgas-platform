import { Flame, Plus } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import {
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelLog,
  PanelPage,
  PanelSection,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import type { ProductChange } from 'interfaces/managed-products';
import { formatMoney, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedProducts, useProductChanges } from 'queries/managed-products';

import { NewProductForm } from './product-form';
import { ProductRow } from './product-row';

/** Quién cambió qué y cuándo. */
const ProductChanges = () => {
  const { t, i18n } = useTranslation();
  const changes = useProductChanges();
  const what = ({ price, isActiveTo }: ProductChange) =>
    price
      ? t('managedProducts.changes.price', {
          from: formatMoney(price.from, i18n.language),
          to: formatMoney(price.to, i18n.language),
        })
      : t(`managedProducts.changes.${isActiveTo ? 'resumed' : 'stopped'}`);

  return (
    <PanelSection title={t('managedProducts.changes.title')}>
      {changes.isError && <Alert variant="error">{t('managedProducts.changes.error')}</Alert>}
      {changes.data?.length === 0 && (
        <p className={panelStyles.meta}>{t('managedProducts.changes.empty')}</p>
      )}
      {changes.data && changes.data.length > 0 && (
        <PanelLog
          entries={changes.data.map((change) => ({
            id: change.id,
            at: change.changedAt,
            author: change.authorName,
            text: (
              <>
                <strong>{localized(change.name, i18n.language)}</strong>: {what(change)}
              </>
            ),
          }))}
        />
      )}
    </PanelSection>
  );
};

const STATUSES = ['onSale', 'notOnSale'];

const ProductsList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const products = useManagedProducts();
  const [isAdding, setIsAdding] = useState(false);
  /** Cómo fue lo último que se hizo. */
  const [notice, setNotice] = useState<string | null>(null);
  const status = STATUSES.find((value) => value === params.get('status')) ?? '';
  const withStatus = (value: string) =>
    products.data?.filter(({ isActive }) => !value || isActive === (value === 'onSale')) ?? [];
  const found = withStatus(status);
  usePageTitle(t('managedProducts.title'));

  return (
    <PanelPage
      title={t('managedProducts.title')}
      lead={t('managedProducts.lead')}
      action={
        !isAdding && (
          <Button
            iconStart={<Plus aria-hidden="true" />}
            onClick={() => {
              setNotice(null);
              setIsAdding(true);
            }}
          >
            {t('managedProducts.add')}
          </Button>
        )
      }
    >
      {isAdding && (
        <PanelSection title={t('managedProducts.new')}>
          <p>{t('managedProducts.newLead')}</p>
          <NewProductForm
            onClose={() => setIsAdding(false)}
            onSaved={(name) => {
              setIsAdding(false);
              setNotice(t('managedProducts.created', { name }));
            }}
          />
        </PanelSection>
      )}
      {notice && <Alert variant="success">{notice}</Alert>}
      {products.isPending && <PageLoader label={t('managedProducts.loading')} />}
      {products.isError && <Alert variant="error">{t('managedProducts.error')}</Alert>}
      {products.data && (
        <>
          <PanelFilters>
            <SelectField
              label={t('managedOrders.filters.status')}
              placeholder={`${t('managedOrders.filters.all')} (${products.data.length})`}
              value={status}
              options={STATUSES.map((value) => ({
                value,
                label: `${t(`managedProducts.${value}`)} (${withStatus(value).length})`,
              }))}
              onChange={({ target }) => setParams(target.value ? { status: target.value } : {})}
            />
          </PanelFilters>
          {found.length === 0 ? (
            <PanelEmpty
              icon={<Flame />}
              title={t('managedOrders.filters.none')}
              onClear={status ? () => setParams({}) : undefined}
            />
          ) : (
            <PanelCount>{t('managedProducts.count', { count: found.length })}</PanelCount>
          )}
          <ul className={panelStyles.list}>
            {found.map((product) => (
              <ProductRow
                key={product.productId}
                product={product}
                onDeleted={(name) => setNotice(t('managedProducts.deleted', { name }))}
              />
            ))}
          </ul>
          <ProductChanges />
        </>
      )}
    </PanelPage>
  );
};

/** /account/products: altas, textos, precios y qué se vende (solo administradores). */
export const ManagedProducts = () => (
  <StaffOnly roles={['Administrator']}>
    <ProductsList />
  </StaffOnly>
);
