import { Spinner } from 'components/spinner';

import styles from './page-loader.module.css';

interface PageLoaderProps {
  /** Texto para lectores de pantalla. */
  label: string;
}

/** Indicador de carga a pantalla completa. */
export const PageLoader = ({ label }: PageLoaderProps) => (
  <div className={styles.loader}>
    <Spinner size="lg" label={label} />
  </div>
);
