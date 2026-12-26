import { Package } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import newCylinder from 'src/assets/products/cilindro-nuevo-10kg.webp';
import newCylinderMedium from 'src/assets/products/cilindro-nuevo-10kg-900.webp';
import newCylinderSmall from 'src/assets/products/cilindro-nuevo-10kg-600.webp';
import installationModule from 'src/assets/products/modulo-instalacion.webp';
import installationModuleMedium from 'src/assets/products/modulo-instalacion-900.webp';
import installationModuleSmall from 'src/assets/products/modulo-instalacion-600.webp';
import refill from 'src/assets/products/recarga-10kg.webp';
import refillMedium from 'src/assets/products/recarga-10kg-900.webp';
import refillSmall from 'src/assets/products/recarga-10kg-600.webp';
import type { ProductType } from 'interfaces/catalog';

import styles from './product-image.module.css';

const IMAGES: Record<ProductType, { full: string; medium: string; small: string }> = {
  newCylinder: { full: newCylinder, medium: newCylinderMedium, small: newCylinderSmall },
  refill: { full: refill, medium: refillMedium, small: refillSmall },
  installationModule: {
    full: installationModule,
    medium: installationModuleMedium,
    small: installationModuleSmall,
  },
};

interface ProductImageProps {
  type: ProductType;
  slug: string;
  /** `eager` donde es lo primero que se ve (ficha del producto y primera del catálogo). */
  loading?: 'lazy' | 'eager';
  /** Ancho con el que se ve (atributo `sizes`); por defecto, el de la ficha. */
  sizes?: string;
}

/**
 * Imagen de cada producto, creada en 3D hasta tener fotos reales. La del módulo enseña sus piezas:
 * otro accesorio lleva un dibujo.
 */
export const ProductImage = ({
  type,
  slug,
  loading = 'lazy',
  sizes = '(width < 768px) 90vw, 560px',
}: ProductImageProps) => {
  const { t } = useTranslation();
  const { full, medium, small } = IMAGES[type];

  if (type === 'installationModule' && slug !== 'modulo-instalacion') {
    return (
      <div className={`${styles.frame} ${styles.placeholder}`}>
        <Package aria-hidden="true" />
      </div>
    );
  }

  return (
    <div className={styles.frame}>
      <img
        className={styles.image}
        src={full}
        srcSet={`${small} 600w, ${medium} 900w, ${full} 1200w`}
        sizes={sizes}
        width={1200}
        height={900}
        loading={loading}
        alt={t(`products.imageAlt.${type}`)}
      />
    </div>
  );
};
