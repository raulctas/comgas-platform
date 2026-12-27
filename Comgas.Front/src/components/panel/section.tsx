import { type ReactNode, useId } from 'react';

import styles from './panel.module.css';

interface PanelSectionProps {
  title: ReactNode;
  /** Un filtro que solo afecta a este bloque, a la derecha del título. */
  control?: ReactNode;
  className?: string;
  children: ReactNode;
}

/** Un bloque con título, dentro de una caja. */
export const PanelSection = ({ title, control, className, children }: PanelSectionProps) => {
  const id = useId();
  return (
    <section
      className={className ? `${styles.section} ${className}` : styles.section}
      aria-labelledby={id}
    >
      <div className={styles.sectionHead}>
        <h2 id={id}>{title}</h2>
        {control}
      </div>
      {children}
    </section>
  );
};
