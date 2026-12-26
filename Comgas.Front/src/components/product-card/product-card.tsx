import { ArrowRight, Cylinder, RefreshCw, Wrench } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import type { Product, ProductType } from 'interfaces/catalog';
import { formatMoney, localized } from 'libs/format';
import { ProductImage } from 'components/product-image';

import styles from './product-card.module.css';

const ICONS: Record<ProductType, typeof Cylinder> = {
  newCylinder: Cylinder,
  refill: RefreshCw,
  installationModule: Wrench,
};

interface ProductCardProps {
  product: Product;
  /** Ficha del servicio. */
  to: string;
  /** Nivel del título según la página (por defecto h3). */
  headingLevel?: 2 | 3;
  /** Imagen del servicio en lugar del icono (catálogo). */
  showImage?: boolean;
  /** `eager` si la imagen se ve nada más entrar. */
  imageLoading?: 'lazy' | 'eager';
}

/**
 * Tarjeta de un producto: nombre, para quién es, precio y enlace a su ficha. De los tres de
 * arranque, además, para quién es y la unidad del precio (`products.items.<slug>`).
 */
export const ProductCard = ({
  product,
  to,
  headingLevel = 3,
  showImage = false,
  imageLoading = 'lazy',
}: ProductCardProps) => {
  const { t, i18n } = useTranslation();
  const Icon = ICONS[product.type];
  const Heading = `h${headingLevel}` as const;
  const key = `products.items.${product.slug}`;

  return (
    <article className={styles.card}>
      {showImage ? (
        <ProductImage
          type={product.type}
          slug={product.slug}
          loading={imageLoading}
          sizes="(width < 768px) 85vw, 340px"
        />
      ) : (
        <span className={styles.icon} aria-hidden="true">
          <Icon size={28} />
        </span>
      )}
      <Heading className={styles.name}>
        <Link to={to} className={styles.link}>
          {localized(product.name, i18n.language)}
        </Link>
      </Heading>
      <p className={styles.description}>{localized(product.description, i18n.language)}</p>
      <p className={styles.audience}>{t(`${key}.audience`, '')}</p>
      <p className={styles.price}>
        <span className={styles.amount}>{formatMoney(product.price, i18n.language)}</span>
        <span className={styles.unit}>{t(`${key}.priceUnit`, '')}</span>
      </p>
      <span className={styles.more} aria-hidden="true">
        {t('products.seeDetails')}
        <ArrowRight size={18} />
      </span>
    </article>
  );
};
