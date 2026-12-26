import { ArrowRight, CircleCheck, Clock, FileText, PackageX, QrCode } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Breadcrumbs } from 'components/breadcrumbs';
import { Button, ButtonLink } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { ProductCard } from 'components/product-card';
import { ProductImage } from 'components/product-image';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatMoney, localized } from 'libs/format';
import { NotFound } from 'pages/not-found';
import { useProduct, useProducts } from 'queries/catalog';

import styles from './product-detail.module.css';

/** Ficha de un servicio: precio, qué incluye, para quién es y botón de comprar. */
export const ProductDetail = () => {
  const { slug = '' } = useParams();
  const { t, i18n } = useTranslation();
  const { data: product, isPending, isError, error, refetch } = useProduct(slug);
  const { data: products } = useProducts();
  const key = `products.items.${slug}`;
  usePageTitle(product ? localized(product.name, i18n.language) : null);

  if (isError && 'isNotFound' in error && error.isNotFound) {
    // Lo conocemos, pero el administrador ha dejado de venderlo por ahora.
    if (slug && i18n.exists(`${key}.name`)) {
      return (
        <div className={styles.page}>
          <EmptyState
            icon={<PackageX />}
            title={t('productDetail.notOnSale', { name: t(`${key}.name`) })}
            action={<ButtonLink to={routes.products}>{t('productDetail.seeOthers')}</ButtonLink>}
          />
        </div>
      );
    }
    return <NotFound />;
  }

  if (isPending) {
    return (
      <div className={styles.loading}>
        <Spinner label={t('productDetail.loading')} />
      </div>
    );
  }

  if (isError) {
    return (
      <div className={styles.page}>
        <Alert
          variant="error"
          title={t('productDetail.error')}
          action={
            <Button variant="outline" onClick={() => void refetch()}>
              {t('common.retry')}
            </Button>
          }
        />
      </div>
    );
  }

  const name = localized(product.name, i18n.language);
  const includes = t(`${key}.includes`, { returnObjects: true, defaultValue: [] }) as string[];
  const others = (products ?? []).filter(({ id }) => id !== product.id);

  return (
    <div className={styles.page}>
      <Breadcrumbs
        items={[
          { label: t('common.home'), to: routes.home },
          { label: t('productsPage.title'), to: routes.products },
          { label: name },
        ]}
      />

      <article className={styles.product}>
        <div className={styles.media}>
          <ProductImage type={product.type} slug={product.slug} loading="eager" />
        </div>

        <div className={styles.summary}>
          <h1 className={styles.name}>{name}</h1>
          <p className={styles.description}>{localized(product.description, i18n.language)}</p>

          <div className={styles.buyBox}>
            <p className={styles.price}>
              <span className={styles.amount}>{formatMoney(product.price, i18n.language)}</span>
              <span className={styles.unit}>{t(`${key}.priceUnit`, '')}</span>
            </p>
            <p className={styles.audience}>{t(`${key}.audience`, '')}</p>
            <ButtonLink
              to={`${routes.buy}?product=${product.slug}`}
              size="lg"
              fullWidth
              iconEnd={<ArrowRight aria-hidden="true" size={20} />}
            >
              {t('productDetail.buyCta')}
            </ButtonLink>
          </div>
        </div>

        {includes.length > 0 && (
          <section className={styles.includes} aria-labelledby="product-includes">
            <h2 id="product-includes">{t('productDetail.includesTitle')}</h2>
            <ul>
              {includes.map((item) => (
                <li key={item}>
                  <CircleCheck aria-hidden="true" size={20} />
                  <span>{item}</span>
                </li>
              ))}
            </ul>
          </section>
        )}

        <section className={styles.pickup} aria-labelledby="product-pickup">
          <h2 id="product-pickup">{t('productDetail.pickupTitle')}</h2>
          <ul>
            <li>
              <Clock aria-hidden="true" size={20} />
              <span>{t('productDetail.pickup.when')}</span>
            </li>
            <li>
              <QrCode aria-hidden="true" size={20} />
              <span>{t('productDetail.pickup.how')}</span>
            </li>
            <li>
              <FileText aria-hidden="true" size={20} />
              <span>{t('productDetail.pickup.invoice')}</span>
            </li>
          </ul>
        </section>
      </article>

      {others.length > 0 && (
        <section aria-labelledby="product-others" className={styles.others}>
          <h2 id="product-others">{t('productDetail.othersTitle')}</h2>
          <ul>
            {others.map((other) => (
              <li key={other.id}>
                <ProductCard product={other} to={routes.productDetail(other.slug)} />
              </li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
};
