import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { ProductCard } from 'components/product-card';
import { ProductCardSkeleton } from 'components/product-card-skeleton';
import { routes } from 'constants/routes';
import { useProducts } from 'queries/catalog';

import styles from './home.module.css';

export const ServicesSection = () => {
  const { t } = useTranslation();
  const { data: products, isPending, isError, refetch } = useProducts();

  return (
    <section className={styles.section} aria-labelledby="home-services">
      <div className={styles.container}>
        <header className={styles.sectionHeader}>
          <p className={styles.eyebrow}>{t('home.services.eyebrow')}</p>
          <h2 id="home-services">{t('home.services.title')}</h2>
          <p className={styles.sectionLead}>{t('home.services.lead')}</p>
        </header>

        {isPending && (
          <ul
            className={styles.productGrid}
            aria-busy="true"
            aria-label={t('home.services.loading')}
          >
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
          <ul className={styles.productGrid}>
            {products.map((product) => (
              <li key={product.id}>
                <ProductCard product={product} to={routes.productDetail(product.slug)} showImage />
              </li>
            ))}
          </ul>
        )}

        <div className={styles.sectionFooter}>
          <ButtonLink to={routes.products} variant="outline">
            {t('home.services.allCta')}
          </ButtonLink>
        </div>
      </div>
    </section>
  );
};
