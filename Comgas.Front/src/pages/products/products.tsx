import { Info, PackageCheck, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Breadcrumbs } from 'components/breadcrumbs';
import { Button } from 'components/button';
import { ProductCard } from 'components/product-card';
import { ProductCardSkeleton } from 'components/product-card-skeleton';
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
  const { data: products, isPending, isError, refetch } = useProducts();

  return (
    <div className={styles.page}>
      <Breadcrumbs
        items={[{ label: t('common.home'), to: routes.home }, { label: t('productsPage.title') }]}
      />

      <header className={styles.header}>
        <h1>{t('productsPage.title')}</h1>
        <p className={styles.lead}>{t('productsPage.lead')}</p>
      </header>

      {isPending && (
        <ul className={styles.grid} aria-busy="true" aria-label={t('home.services.loading')}>
          {[0, 1, 2].map((index) => (
            <li key={index}>
              <ProductCardSkeleton showImage />
            </li>
          ))}
        </ul>
      )}
      {isError && (
        <Alert
          variant="error"
          title={t('home.services.error')}
          action={
            <Button variant="outline" onClick={() => void refetch()}>
              {t('common.retry')}
            </Button>
          }
        />
      )}
      {products && (
        <ul className={styles.grid}>
          {products.map((product) => (
            <li key={product.id}>
              <ProductCard
                product={product}
                to={routes.productDetail(product.slug)}
                headingLevel={2}
                showImage
              />
            </li>
          ))}
        </ul>
      )}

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
