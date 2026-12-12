import styles from './spinner.module.css';

interface SpinnerProps {
  /** Texto para lectores de pantalla; sin él, el spinner es decorativo. */
  label?: string;
  size?: 'sm' | 'md' | 'lg';
}

export const Spinner = ({ label, size = 'md' }: SpinnerProps) => (
  <span
    className={`${styles.spinner} ${styles[size]}`}
    role={label ? 'status' : undefined}
    aria-label={label}
    aria-hidden={label ? undefined : true}
  />
);
