import { Info, PackageCheck, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Breadcrumbs } from 'components/breadcrumbs';
import { ProductGrid } from 'components/product-grid';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { useProducts } from 'queries/catalog';

import styles from './products.module.css';

const NOTES = [
  { id: 'audience', Icon: Users },
  { id: 'container', Icon: PackageCheck },
  { id: 'noDelivery', Icon: Info },
] as const;

/** Catálogo: los tres servicios con su precio. */
export const Products = () => {
  const { t } = useTranslation();
  usePageTitle(t('productsPage.title'));
  const { data: products, isError, refetch } = useProducts();

  return (
    <div className={styles.page}>
      <Breadcrumbs
        items={[{ label: t('common.home'), to: routes.home }, { label: t('productsPage.title') }]}
      />

      <header className={styles.header}>
        <h1>{t('productsPage.title')}</h1>
        <p className={styles.lead}>{t('productsPage.lead')}</p>
      </header>

      <ProductGrid
        products={products}
        isError={isError}
        onRetry={() => void refetch()}
        headingLevel={2}
      />

      <section className={styles.notes} aria-labelledby="products-notes">
        <h2 id="products-notes" className="visually-hidden">
          {t('productsPage.notesTitle')}
        </h2>
        <ul>
          {NOTES.map(({ id, Icon }) => (
            <li key={id}>
              <Icon aria-hidden="true" size={24} />
              <div>
                <h3>{t(`productsPage.notes.${id}.title`)}</h3>
                <p>{t(`productsPage.notes.${id}.text`)}</p>
              </div>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
};
