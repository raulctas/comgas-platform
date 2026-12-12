import { ReactNode } from 'react';

import styles from './empty-state.module.css';

export interface EmptyStateProps {
  /** Icono decorativo (por ejemplo, de lucide-react). */
  icon?: ReactNode;
  title: ReactNode;
  text?: ReactNode;
  action?: ReactNode;
}

/** Lo que se ve cuando una lista o una búsqueda no tiene resultados. */
export const EmptyState = ({ icon, title, text, action }: EmptyStateProps) => (
  <div className={styles.emptyState}>
    {icon && (
      <span className={styles.icon} aria-hidden="true">
        {icon}
      </span>
    )}
    <p className={styles.title}>{title}</p>
    {text && <p className={styles.text}>{text}</p>}
    {action && <div className={styles.action}>{action}</div>}
  </div>
);
