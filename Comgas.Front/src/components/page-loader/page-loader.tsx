import styles from './page-loader.module.css';

interface PageLoaderProps {
  /** Texto para lectores de pantalla. */
  label: string;
}

/** Indicador de carga a pantalla completa. */
export const PageLoader = ({ label }: PageLoaderProps) => (
  <div className={styles.loader}>
    <div className={styles.spinner} role="status" aria-label={label} />
  </div>
);
