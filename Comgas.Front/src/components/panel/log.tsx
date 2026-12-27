import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';

import { formatDateTime } from 'libs/format';

import styles from './panel.module.css';

export interface PanelLogEntry {
  id: string;
  /** Fecha y hora ISO. */
  at: string;
  author?: string | null;
  text: ReactNode;
}

/** Lo que ha pasado, con su fecha y quién lo hizo: historial, cambios, llamadas y notas. */
export const PanelLog = ({ entries }: { entries: PanelLogEntry[] }) => {
  const { i18n } = useTranslation();
  return (
    <ol className={styles.log}>
      {entries.map(({ id, at, author, text }) => (
        <li key={id}>
          <p>{text}</p>
          <span className={styles.meta}>
            <time dateTime={at}>{formatDateTime(at, i18n.language)}</time>
            {author && ` · ${author}`}
          </span>
        </li>
      ))}
    </ol>
  );
};
