import type { ReactNode } from 'react';

import styles from './panel.module.css';

type PanelTabsProps<T extends string> = {
  /** Para enlazar cada pestaña con su contenido; único en la página. */
  id: string;
  label: string;
  tabs: { value: T; label: string }[];
  value: T;
  onChange: (value: T) => void;
  children: ReactNode;
};

/** Pestañas de un listado del panel, con el contenido de la elegida. */
export const PanelTabs = <T extends string>({
  id,
  label,
  tabs,
  value,
  onChange,
  children,
}: PanelTabsProps<T>) => (
  <>
    <div className={styles.tabs} role="tablist" aria-label={label}>
      {tabs.map((tab) => (
        <button
          key={tab.value}
          type="button"
          role="tab"
          id={`${id}-tab-${tab.value}`}
          aria-selected={tab.value === value}
          aria-controls={`${id}-panel`}
          className={styles.tab}
          onClick={() => onChange(tab.value)}
        >
          {tab.label}
        </button>
      ))}
    </div>
    <div
      id={`${id}-panel`}
      role="tabpanel"
      aria-labelledby={`${id}-tab-${value}`}
      className={styles.tabPanel}
    >
      {children}
    </div>
  </>
);
