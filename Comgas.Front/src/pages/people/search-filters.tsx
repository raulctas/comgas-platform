import type { ReactNode } from 'react';
import { Search } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';
import { SelectField, type SelectOption } from 'components/select-field';
import { TextField } from 'components/text-field';

import styles from '../managed-orders/managed-orders.module.css';

interface SearchFiltersProps {
  label: string;
  maxLength: number;
  search: string;
  status: string;
  statusOptions: SelectOption[];
  onChange: (next: { search?: string; status?: string }) => void;
  /** Un tercer filtro. */
  children?: ReactNode;
}

/** Buscar por texto y filtrar por estado. */
export const SearchFilters = ({
  label,
  maxLength,
  search,
  status,
  statusOptions,
  onChange,
  children,
}: SearchFiltersProps) => {
  const { t } = useTranslation();
  return (
    <form
      // Al limpiar los filtros o volver atrás, el campo muestra otra vez lo que dice la dirección.
      key={search}
      role="search"
      className={children ? styles.filters : `${styles.filters} ${styles.twoFilters}`}
      onSubmit={(event) => {
        event.preventDefault();
        onChange({ search: String(new FormData(event.currentTarget).get('search')).trim() });
      }}
    >
      <div className={styles.search}>
        <TextField
          label={label}
          type="search"
          name="search"
          maxLength={maxLength}
          defaultValue={search}
        />
        <Button type="submit" variant="outline" iconStart={<Search aria-hidden="true" />}>
          {t('managedOrders.filters.submit')}
        </Button>
      </div>
      <SelectField
        label={t('managedOrders.filters.status')}
        placeholder={t('managedOrders.filters.all')}
        value={status}
        options={statusOptions}
        onChange={(event) => onChange({ status: event.target.value })}
      />
      {children}
    </form>
  );
};
