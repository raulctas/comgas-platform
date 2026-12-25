import { useTranslation } from 'react-i18next';

import newCylinder from 'src/assets/products/cilindro-nuevo-10kg.webp';
import newCylinderSmall from 'src/assets/products/cilindro-nuevo-10kg-600.webp';
import installationModule from 'src/assets/products/modulo-instalacion.webp';
import installationModuleSmall from 'src/assets/products/modulo-instalacion-600.webp';
import refill from 'src/assets/products/recarga-10kg.webp';
import refillSmall from 'src/assets/products/recarga-10kg-600.webp';
import type { ProductType } from 'interfaces/catalog';

import styles from './product-image.module.css';

const IMAGES: Record<ProductType, { full: string; small: string }> = {
  newCylinder: { full: newCylinder, small: newCylinderSmall },
  refill: { full: refill, small: refillSmall },
  installationModule: { full: installationModule, small: installationModuleSmall },
};

interface ProductImageProps {
  type: ProductType;
  /** `eager` donde es lo primero que se ve (ficha del producto). */
  loading?: 'lazy' | 'eager';
}

/**
 * Imagen de cada producto, creada en 3D. Lleva la marca «Imagen ilustrativa» para no
 * confundirla con una foto; se quita cuando haya fotos reales.
 */
export const ProductImage = ({ type, loading = 'lazy' }: ProductImageProps) => {
  const { t } = useTranslation();
  const { full, small } = IMAGES[type];

  return (
    <figure className={styles.figure}>
      <img
        className={styles.image}
        src={full}
        srcSet={`${small} 600w, ${full} 1200w`}
        sizes="(width < 768px) 90vw, 560px"
        width={1200}
        height={900}
        loading={loading}
        alt={t(`products.imageAlt.${type}`)}
      />
      <figcaption className={styles.caption}>{t('products.illustrativeImage')}</figcaption>
    </figure>
  );
};
