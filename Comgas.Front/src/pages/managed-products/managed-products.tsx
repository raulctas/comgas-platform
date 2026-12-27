import { Plus } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import type { ProductChange } from 'interfaces/managed-products';
import { formatDateTime, formatMoney, localized } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedProducts, useProductChanges } from 'queries/managed-products';

import { NewProductForm } from './product-form';
import { ProductRow } from './product-row';

import styles from '../managed-orders/managed-orders.module.css';

const ChangeLine = ({ change }: { change: ProductChange }) => {
  const { t, i18n } = useTranslation();
  const what = change.price
    ? t('managedProducts.changes.price', {
        from: formatMoney(change.price.from, i18n.language),
        to: formatMoney(change.price.to, i18n.language),
      })
    : t(`managedProducts.changes.${change.isActiveTo ? 'resumed' : 'stopped'}`);
  return (
    <li>
      <strong>{localized(change.name, i18n.language)}</strong>: {what}
      <br />
      <span className={styles.muted}>
        {formatDateTime(change.changedAt, i18n.language)}
        {change.authorName && ` · ${change.authorName}`}
      </span>
    </li>
  );
};

/** Quién cambió qué y cuándo. */
const ProductChanges = () => {
  const { t } = useTranslation();
  const changes = useProductChanges();

  return (
    <section className={styles.productChanges} aria-labelledby="product-changes">
      <h2 id="product-changes">{t('managedProducts.changes.title')}</h2>
      {changes.isError && <Alert variant="error">{t('managedProducts.changes.error')}</Alert>}
      {changes.data?.length === 0 && <p>{t('managedProducts.changes.empty')}</p>}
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
  usePageTitle(t('managedProducts.title'));

  return (
    <div className={styles.page}>
      <div className={styles.titleRow}>
        <h1>{t('managedProducts.title')}</h1>
        {!isAdding && (
          <Button
            iconStart={<Plus aria-hidden="true" />}
            onClick={() => {
              setNotice(null);
              setIsAdding(true);
            }}
          >
            {t('managedProducts.add')}
          </Button>
        )}
      </div>
      <p className={styles.productsLead}>{t('managedProducts.lead')}</p>
      {isAdding && (
        <section className={styles.card} aria-labelledby="new-product">
          <h2 id="new-product">{t('managedProducts.new')}</h2>
          <p>{t('managedProducts.newLead')}</p>
          <NewProductForm
            onClose={() => setIsAdding(false)}
            onSaved={(name) => {
              setIsAdding(false);
              setNotice(t('managedProducts.created', { name }));
            }}
          />
        </section>
      )}
      {notice && <Alert variant="success">{notice}</Alert>}
      {products.isPending && <PageLoader label={t('managedProducts.loading')} />}
      {products.isError && <Alert variant="error">{t('managedProducts.error')}</Alert>}
      {products.data && (
        <>
          <div className={styles.narrow}>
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
          </div>
          <p className={styles.count} role="status">
            {t('managedProducts.count', { count: withStatus(status).length })}
          </p>
          <ul className={styles.list}>
            {withStatus(status).map((product) => (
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
    </div>
  );
};

/** /account/products: altas, textos, precios y qué se vende (solo administradores). */
export const ManagedProducts = () => (
  <StaffOnly roles={['Administrator']}>
    <ProductsList />
  </StaffOnly>
);
