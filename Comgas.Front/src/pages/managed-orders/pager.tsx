import { ChevronLeft, ChevronRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';

import styles from './managed-orders.module.css';

type PagerProps = {
  pageIndex: number;
  totalPages: number;
  onChange: (pageIndex: number) => void;
};

/** Anterior y siguiente de un listado del panel; con una sola página no sale. */
export const Pager = ({ pageIndex, totalPages, onChange }: PagerProps) => {
  const { t } = useTranslation();

  if (totalPages <= 1) {
    return null;
  }
  return (
    <nav className={styles.pager} aria-label={t('managedOrders.pages')}>
      <Button
        variant="outline"
        iconStart={<ChevronLeft aria-hidden="true" />}
        disabled={pageIndex === 0}
        onClick={() => onChange(pageIndex - 1)}
      >
        {t('managedOrders.previous')}
      </Button>
      <span>{t('managedOrders.page', { page: pageIndex + 1, total: totalPages })}</span>
      <Button
        variant="outline"
        iconEnd={<ChevronRight aria-hidden="true" />}
        disabled={pageIndex + 1 >= totalPages}
        onClick={() => onChange(pageIndex + 1)}
      >
        {t('managedOrders.next')}
      </Button>
    </nav>
  );
};
