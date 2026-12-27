import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';

import styles from './panel.module.css';

/** Varias cifras juntas: dos por fila en el móvil y tres en pantallas grandes, salvo que sean dos. */
export const PanelStats = ({
  isPair = false,
  children,
}: {
  isPair?: boolean;
  children: ReactNode;
}) => <ul className={isPair ? `${styles.stats} ${styles.pair}` : styles.stats}>{children}</ul>;

interface PanelStatProps {
  label: string;
  value: ReactNode;
  detail?: ReactNode;
  /** El listado que hay detrás de la cifra. */
  to?: string;
  isProblem?: boolean;
}

export const PanelStat = ({ label, value, detail, to, isProblem = false }: PanelStatProps) => {
  const className = [styles.stat, to && styles.clickable, isProblem && styles.statProblem]
    .filter(Boolean)
    .join(' ');
  const content = (
    <>
      <span>{label}</span> <span className={styles.statValue}>{value}</span>
      {detail && <span>{detail}</span>}
    </>
  );
  return (
    <li>
      {to ? (
        <Link to={to} className={className}>
          {content}
        </Link>
      ) : (
        <div className={className}>{content}</div>
      )}
    </li>
  );
};
