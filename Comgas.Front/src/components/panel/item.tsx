import type { ReactNode } from 'react';

import styles from './panel.module.css';

interface PanelItemHeadProps {
  title: ReactNode;
  /** Los datos, debajo del nombre. */
  details?: ReactNode;
  /** El estado o el importe, a la derecha. */
  aside?: ReactNode;
}

export const PanelItemHead = ({ title, details, aside }: PanelItemHeadProps) => (
  <div className={styles.itemHead}>
    <div className={styles.itemMain}>
      <h2 className={styles.itemTitle}>{title}</h2>
      {details}
    </div>
    {aside && <div className={styles.itemAside}>{aside}</div>}
  </div>
);

/** Un elemento de una lista: nombre, datos, estado y, debajo, lo que se puede hacer con él. */
export const PanelItem = ({ children, ...head }: PanelItemHeadProps & { children?: ReactNode }) => (
  <li className={styles.item}>
    <PanelItemHead {...head} />
    {children}
  </li>
);
