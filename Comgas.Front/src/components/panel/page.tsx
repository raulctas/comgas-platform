import type { ReactNode } from 'react';
import { ArrowLeft } from 'lucide-react';
import { Link } from 'react-router-dom';

import styles from './panel.module.css';

interface PanelPageProps {
  title: ReactNode;
  /** Qué se hace aquí, en una o dos frases. */
  lead?: ReactNode;
  /** Etiquetas de estado, al lado del título. */
  badges?: ReactNode;
  /** El botón principal de la página. */
  action?: ReactNode;
  /** En una ficha, el listado del que se viene. */
  back?: { to: string; label: string };
  /** Una columna estrecha, para usar en el móvil. */
  isNarrow?: boolean;
  children: ReactNode;
}

/** Una página de la cuenta: volver, título con su estado, botón principal, explicación y contenido. */
export const PanelPage = ({
  title,
  lead,
  badges,
  action,
  back,
  isNarrow = false,
  children,
}: PanelPageProps) => (
  <div className={isNarrow ? `${styles.page} ${styles.narrow}` : styles.page}>
    {back && (
      <Link to={back.to} className={styles.back}>
        <ArrowLeft aria-hidden="true" />
        {back.label}
      </Link>
    )}
    <div className={styles.header}>
      <div className={styles.heading}>
        <h1>{title}</h1>
        {badges}
      </div>
      {action}
    </div>
    {lead && <p className={styles.lead}>{lead}</p>}
    {children}
  </div>
);
