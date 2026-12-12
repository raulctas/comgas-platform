import { ChevronRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import styles from './breadcrumbs.module.css';

export interface BreadcrumbItem {
  label: string;
  /** Sin destino: es la página actual. */
  to?: string;
}

/** Migas de pan; la última es la página actual (aria-current). */
export const Breadcrumbs = ({ items }: { items: BreadcrumbItem[] }) => {
  const { t } = useTranslation();

  return (
    <nav aria-label={t('common.breadcrumbs')} className={styles.breadcrumbs}>
      <ol>
        {items.map((item, index) => (
          <li key={item.label}>
            {index > 0 && (
              <ChevronRight aria-hidden="true" size={14} className={styles.separator} />
            )}
            {item.to ? (
              <Link to={item.to}>{item.label}</Link>
            ) : (
              <span aria-current="page">{item.label}</span>
            )}
          </li>
        ))}
      </ol>
    </nav>
  );
};
