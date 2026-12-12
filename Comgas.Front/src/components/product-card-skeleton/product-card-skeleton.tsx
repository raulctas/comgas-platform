import styles from './product-card-skeleton.module.css';

interface ProductCardSkeletonProps {
  /** Con hueco de imagen, como ProductCard con `showImage`. */
  showImage?: boolean;
}

/**
 * Hueco de una tarjeta de servicio mientras llegan los datos, del mismo tamaño que
 * la real: así el contenido de debajo no salta al cargar (CLS, F1-15). Decorativo:
 * quien lo usa anuncia la carga.
 */
export const ProductCardSkeleton = ({ showImage = false }: ProductCardSkeletonProps) => (
  <div className={styles.card} aria-hidden="true">
    {showImage ? <div className={styles.image} /> : <div className={styles.icon} />}
    <div className={`${styles.bar} ${styles.title}`} />
    <div className={styles.bar} />
    <div className={`${styles.bar} ${styles.short}`} />
    <div className={`${styles.bar} ${styles.muted}`} />
    <div className={`${styles.bar} ${styles.price}`} />
    <div className={`${styles.bar} ${styles.link}`} />
  </div>
);
