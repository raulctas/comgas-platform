import { type FormEvent, type ReactNode } from 'react';
import { Search, SearchX } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { TextField } from 'components/text-field';

import styles from './panel.module.css';

interface PanelFiltersProps {
  search?: {
    label: string;
    value: string;
    maxLength: number;
    onSearch: (text: string) => void;
  };
  /** Las listas, siempre en este orden: estado, punto o provincia y periodo. */
  children?: ReactNode;
}

/** Los filtros de un listado: buscar por texto, si se puede, y las listas. */
export const PanelFilters = ({ search, children }: PanelFiltersProps) => {
  const { t } = useTranslation();

  if (!search) {
    return <div className={styles.filters}>{children}</div>;
  }
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    search.onSearch(String(new FormData(event.currentTarget).get('search')).trim());
  };
  return (
    // Con la clave, al quitar los filtros o volver atrás el campo muestra lo que dice la dirección.
    <form key={search.value} role="search" className={styles.filters} onSubmit={submit}>
      <div className={styles.search}>
        <TextField
          label={search.label}
          type="search"
          name="search"
          maxLength={search.maxLength}
          defaultValue={search.value}
        />
        <Button type="submit" variant="outline" iconStart={<Search aria-hidden="true" />}>
          {t('managedOrders.filters.submit')}
        </Button>
      </div>
      {children}
    </form>
  );
};

/** Cuántos hay, encima de la lista. */
export const PanelCount = ({ children }: { children: ReactNode }) => (
  <p className={styles.count} role="status">
    {children}
  </p>
);

/** Cuando no hay nada: si es por los filtros, con el botón de quitarlos. */
export const PanelEmpty = ({
  icon,
  title,
  onClear,
}: {
  icon: ReactNode;
  title: string;
  /** Solo si hay algún filtro puesto. */
  onClear?: () => void;
}) => {
  const { t } = useTranslation();
  return (
    <EmptyState
      icon={onClear ? <SearchX /> : icon}
      title={title}
      action={
        onClear && (
          <Button variant="outline" onClick={onClear}>
            {t('managedOrders.filters.clear')}
          </Button>
        )
      }
    />
  );
};
