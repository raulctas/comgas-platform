import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { ProductCard } from 'components/product-card';
import { ProductCardSkeleton } from 'components/product-card-skeleton';
import { routes } from 'constants/routes';
import type { Product } from 'interfaces/catalog';

import styles from './product-grid.module.css';

interface ProductGridProps {
  /** Sin productos todavía: se están pidiendo o, con `isError`, no se han podido traer. */
  products?: Product[];
  isError: boolean;
  onRetry: () => void;
  headingLevel?: 2 | 3;
}

/** Los productos con su imagen y su precio, y su estado de carga o de error. */
export const ProductGrid = ({ products, isError, onRetry, headingLevel }: ProductGridProps) => {
  const { t } = useTranslation();

  if (products) {
    return (
      <ul className={styles.grid}>
        {products.map((product, index) => (
          <li key={product.id}>
            <ProductCard
              product={product}
              to={routes.productDetail(product.slug)}
              headingLevel={headingLevel}
              showImage
              imageLoading={index === 0 ? 'eager' : 'lazy'}
            />
          </li>
        ))}
      </ul>
    );
  }
  if (isError) {
    return (
      <Alert
        variant="error"
        title={t('home.services.error')}
        action={
          <Button variant="outline" onClick={onRetry}>
            {t('common.retry')}
          </Button>
        }
      />
    );
  }
  return (
    <ul className={styles.grid} aria-busy="true" aria-label={t('home.services.loading')}>
      {[0, 1, 2].map((index) => (
        <li key={index}>
          <ProductCardSkeleton showImage />
        </li>
      ))}
    </ul>
  );
};
