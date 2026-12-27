import type { ReactNode } from 'react';

import styles from './panel.module.css';

export type BadgeTone = 'success' | 'info' | 'warning' | 'error' | 'neutral' | 'test';

/** Un estado: el mismo color significa lo mismo en todas las páginas. */
export const Badge = ({ tone, children }: { tone: BadgeTone; children: ReactNode }) => (
  <span className={`${styles.badge} ${styles[`${tone}Tone`]}`}>{children}</span>
);
