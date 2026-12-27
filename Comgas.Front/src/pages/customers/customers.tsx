import { useState } from 'react';
import { UserPlus, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import { CUSTOMER_STATUSES } from 'interfaces/people';
import { Pager, StaffOnly } from 'pages/managed-orders';
import { SearchFilters } from 'pages/people';
import { useCurrentUser } from 'queries/accounts';
import { useOrderPickupPoints } from 'queries/managed-orders';
import { useCustomers } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';
import { CustomerForm } from './customer-form';
import { CustomerRow } from './customer-row';

/** El límite de la API. */
const SEARCH_MAX_LENGTH = 60;

const CustomersList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const role = useCurrentUser().data?.role;
  const isAdministrator = role === 'Administrator';
  const search = (params.get('search') ?? '').trim().slice(0, SEARCH_MAX_LENGTH);
  const status = CUSTOMER_STATUSES.find((item) => item === params.get('status'));
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const pickupPointId = params.get('point') ?? '';
  const isFiltered = Boolean(search || status || pickupPointId);
  const points = useOrderPickupPoints().data ?? [];
  const customers = useCustomers({ search, status, pickupPointId, pageIndex });
  const [isAdding, setIsAdding] = useState(false);
  /** Cómo fue lo último que se hizo. */
  const [notice, setNotice] = useState<string | null>(null);
  const title = t(role === 'Manager' ? 'customers.mine' : 'customers.all');
  usePageTitle(title);

  /** Cambia lo que se indique y conserva lo demás; salvo al pasar de página, vuelve a la primera. */
  const goTo = (next: { search?: string; status?: string; point?: string; page?: number }) => {
    const query = new URLSearchParams();
    const values = {
      search: next.search ?? search,
      status: next.status ?? status,
      point: next.point ?? pickupPointId,
      page: next.page ? String(next.page) : '',
    };
    Object.entries(values).forEach(([key, value]) => value && query.set(key, value));
    setParams(query);
  };

  return (
    <div className={styles.page}>
      <div className={styles.titleRow}>
        <h1>{title}</h1>
        {isAdministrator && !isAdding && (
          <Button
            iconStart={<UserPlus aria-hidden="true" />}
            onClick={() => {
              setNotice(null);
              setIsAdding(true);
            }}
          >
            {t('customers.add')}
          </Button>
        )}
      </div>
      {isAdding && (
        <section className={styles.card} aria-labelledby="new-customer">
          <h2 id="new-customer">{t('customers.new')}</h2>
          <CustomerForm
            onClose={() => setIsAdding(false)}
            onSaved={(name) => {
              setIsAdding(false);
              setNotice(t('people.invited', { name }));
            }}
          />
        </section>
      )}
      <SearchFilters
        label={t('customers.search')}
        maxLength={SEARCH_MAX_LENGTH}
        search={search}
        status={status ?? ''}
        statusOptions={CUSTOMER_STATUSES.map((value) => ({
          value,
          label: t(`customers.status.${value}`),
        }))}
        onChange={goTo}
      >
        {/* Un gestor solo ve los de sus puntos: con uno, no hay nada que filtrar. */}
        {(role !== 'Manager' || points.length > 1) && (
          <SelectField
            label={t('managedOrders.filters.point')}
            placeholder={t('managedOrders.filters.allPoints')}
            value={pickupPointId}
            options={points.map((point) => ({ value: point.pickupPointId, label: point.name }))}
            onChange={(event) => goTo({ point: event.target.value })}
          />
        )}
      </SearchFilters>
      {notice && <Alert variant="success">{notice}</Alert>}
      {customers.isPending && <PageLoader label={t('customers.loading')} />}
      {customers.isError && <Alert variant="error">{t('customers.error')}</Alert>}
      {customers.data?.items.length === 0 && (
        <EmptyState
          icon={<Users />}
          title={t(isFiltered ? 'customers.notFound' : 'customers.empty')}
          action={
            isFiltered && (
              <Button variant="outline" onClick={() => goTo({ search: '', status: '', point: '' })}>
                {t('managedOrders.filters.clear')}
              </Button>
            )
          }
        />
      )}
      {customers.data && customers.data.items.length > 0 && (
        <>
          <p className={styles.count}>
            {t('customers.count', { count: customers.data.totalCount })}
          </p>
          <ul className={styles.list}>
            {customers.data.items.map((customer) => (
              <CustomerRow
                key={customer.customerId}
                customer={customer}
                canManage={isAdministrator}
                pickupPointId={pickupPointId}
                onNotice={setNotice}
              />
            ))}
          </ul>
          <Pager
            pageIndex={pageIndex}
            totalPages={customers.data.totalPages}
            onChange={(page) => goTo({ page })}
          />
        </>
      )}
    </div>
  );
};

/** /account/customers: los clientes del gestor; el administrador los ve todos y los gestiona, y la dirección solo los consulta. */
export const Customers = () => (
  <StaffOnly roles={['Manager', 'Administrator', 'AdministrativeDirector']}>
    <CustomersList />
  </StaffOnly>
);
