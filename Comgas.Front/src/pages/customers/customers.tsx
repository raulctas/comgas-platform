import { useState } from 'react';
import { UserPlus, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import {
  Pager,
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelPage,
  PanelSection,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import { CUSTOMER_STATUSES } from 'interfaces/people';
import { StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import { useOrderPickupPoints } from 'queries/managed-orders';
import { useCustomers } from 'queries/people';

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
    <PanelPage
      title={title}
      action={
        isAdministrator &&
        !isAdding && (
          <Button
            iconStart={<UserPlus aria-hidden="true" />}
            onClick={() => {
              setNotice(null);
              setIsAdding(true);
            }}
          >
            {t('customers.add')}
          </Button>
        )
      }
    >
      {isAdding && (
        <PanelSection title={t('customers.new')}>
          <CustomerForm
            onClose={() => setIsAdding(false)}
            onSaved={(name) => {
              setIsAdding(false);
              setNotice(t('people.invited', { name }));
            }}
          />
        </PanelSection>
      )}
      <PanelFilters
        search={{
          label: t('customers.search'),
          value: search,
          maxLength: SEARCH_MAX_LENGTH,
          onSearch: (text) => goTo({ search: text }),
        }}
      >
        <SelectField
          label={t('managedOrders.filters.status')}
          placeholder={t('managedOrders.filters.all')}
          value={status ?? ''}
          options={CUSTOMER_STATUSES.map((value) => ({
            value,
            label: t(`customers.status.${value}`),
          }))}
          onChange={(event) => goTo({ status: event.target.value })}
        />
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
      </PanelFilters>
      {notice && <Alert variant="success">{notice}</Alert>}
      {customers.isPending && <PageLoader label={t('customers.loading')} />}
      {customers.isError && <Alert variant="error">{t('customers.error')}</Alert>}
      {customers.data?.items.length === 0 && (
        <PanelEmpty
          icon={<Users />}
          title={t(isFiltered ? 'customers.notFound' : 'customers.empty')}
          onClear={isFiltered ? () => goTo({ search: '', status: '', point: '' }) : undefined}
        />
      )}
      {customers.data && customers.data.items.length > 0 && (
        <>
          <PanelCount>{t('customers.count', { count: customers.data.totalCount })}</PanelCount>
          <ul className={panelStyles.list}>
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
    </PanelPage>
  );
};

/** /account/customers: los clientes del gestor; el administrador los ve todos y los gestiona, y la dirección solo los consulta. */
export const Customers = () => (
  <StaffOnly roles={['Manager', 'Administrator', 'AdministrativeDirector']}>
    <CustomersList />
  </StaffOnly>
);
