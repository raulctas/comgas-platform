import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { usePageTitle } from 'hooks/use-page-title';
import type { ProductChange } from 'interfaces/managed-products';
import { formatDateTime, formatMoney } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedProducts, useProductChanges } from 'queries/managed-products';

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
      <strong>{t(`products.items.${change.slug}.name`)}</strong>: {what}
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

const ProductsList = () => {
  const { t } = useTranslation();
  const products = useManagedProducts();
  usePageTitle(t('managedProducts.title'));

  return (
    <div className={styles.page}>
      <h1>{t('managedProducts.title')}</h1>
      <p className={styles.productsLead}>{t('managedProducts.lead')}</p>
      {products.isPending && <PageLoader label={t('managedProducts.loading')} />}
      {products.isError && <Alert variant="error">{t('managedProducts.error')}</Alert>}
      {products.data && (
        <>
          <ul className={styles.list}>
            {products.data.map((product) => (
              <ProductRow key={product.productId} product={product} />
            ))}
          </ul>
          <ProductChanges />
        </>
      )}
    </div>
  );
};

/** /account/products: precios y qué se vende (solo administradores). */
export const ManagedProducts = () => (
  <StaffOnly administratorOnly>
    <ProductsList />
  </StaffOnly>
);
