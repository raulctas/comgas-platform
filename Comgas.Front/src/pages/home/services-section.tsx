import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { ProductGrid } from 'components/product-grid';
import { routes } from 'constants/routes';
import { useProducts } from 'queries/catalog';

import styles from './home.module.css';

export const ServicesSection = () => {
  const { t } = useTranslation();
  const { data: products, isError, refetch } = useProducts();

  return (
    <section className={styles.section} aria-labelledby="home-services">
      <div className={styles.container}>
        <header className={styles.sectionHeader}>
          <p className={styles.eyebrow}>{t('home.services.eyebrow')}</p>
          <h2 id="home-services">{t('home.services.title')}</h2>
          <p className={styles.sectionLead}>{t('home.services.lead')}</p>
        </header>

        <ProductGrid products={products} isError={isError} onRetry={() => void refetch()} />

        <div className={styles.sectionFooter}>
          <ButtonLink to={routes.products} variant="outline">
            {t('home.services.allCta')}
          </ButtonLink>
        </div>
      </div>
    </section>
  );
};
