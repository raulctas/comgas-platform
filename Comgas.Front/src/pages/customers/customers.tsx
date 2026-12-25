import { Search, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PageLoader } from 'components/page-loader';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { Customer, CustomerContract } from 'interfaces/people';
import { phoneHref } from 'libs/format';
import { Pager, StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import { useCustomers } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';

/** El límite de la API. */
const SEARCH_MAX_LENGTH = 60;

/** Un contrato y sus pedidos; el enlace los abre en la pestaña donde están. */
const ContractLine = ({ contract }: { contract: CustomerContract }) => {
  const { t } = useTranslation();
  return (
    <li>
      <Link to={routes.accountCustomerContract(contract.contractNumber)}>
        {contract.contractNumber}
      </Link>
      {contract.municipalityName && ` · ${contract.municipalityName}`}
      {!contract.isActive && ` · ${t('customers.inactiveContract')}`}
      {' · '}
      {contract.orders > 0 ? (
        <Link to={routes.accountOrdersOfContract(contract.contractNumber, contract.openOrders > 0)}>
          {t('customers.orders', { count: contract.orders })}
          {contract.openOrders > 0 &&
            ` (${t('customers.openOrders', { count: contract.openOrders })})`}
        </Link>
      ) : (
        t('customers.noOrders')
      )}
    </li>
  );
};

const CustomerRow = ({ customer }: { customer: Customer }) => {
  const { t } = useTranslation();
  return (
    <li className={`${styles.row} ${styles.person}`}>
      <div className={styles.rowMain}>
        <strong className={styles.holder}>{customer.fullName}</strong>
        <span className={styles.contact}>
          {customer.phone && <a href={phoneHref(customer.phone)}>{customer.phone}</a>}
          <a href={`mailto:${customer.email}`}>{customer.email}</a>
        </span>
        {customer.contracts.length > 0 ? (
          <ul className={styles.contracts}>
            {customer.contracts.map((contract) => (
              <ContractLine key={contract.contractNumber} contract={contract} />
            ))}
          </ul>
        ) : (
          <span className={styles.muted}>{t('customers.noContract')}</span>
        )}
      </div>
      {!customer.hasAccount && (
        <span className={`${styles.status} ${styles.closed}`}>{t('customers.noAccount')}</span>
      )}
      {customer.hasAccount && !customer.isEmailConfirmed && (
        <span className={`${styles.status} ${styles.closed}`}>{t('customers.unconfirmed')}</span>
      )}
    </li>
  );
};

const CustomersList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const isManager = useCurrentUser().data?.role === 'Manager';
  const search = (params.get('search') ?? '').trim().slice(0, SEARCH_MAX_LENGTH);
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const customers = useCustomers({ search, pageIndex });
  const title = t(isManager ? 'customers.mine' : 'customers.all');
  usePageTitle(title);

  const goTo = (nextSearch: string, page = 0) =>
    setParams({ ...(nextSearch && { search: nextSearch }), ...(page && { page: String(page) }) });

  return (
    <div className={styles.page}>
      <h1>{title}</h1>
      <form
        // Al limpiar la búsqueda o volver atrás, el campo muestra otra vez lo que dice la dirección.
        key={search}
        role="search"
        className={styles.search}
        onSubmit={(event) => {
          event.preventDefault();
          goTo(String(new FormData(event.currentTarget).get('search')).trim());
        }}
      >
        <TextField
          label={t('customers.search')}
          type="search"
          name="search"
          maxLength={SEARCH_MAX_LENGTH}
          defaultValue={search}
        />
        <Button type="submit" variant="outline" iconStart={<Search aria-hidden="true" />}>
          {t('managedOrders.filters.submit')}
        </Button>
      </form>
      {customers.isPending && <PageLoader label={t('customers.loading')} />}
      {customers.isError && <Alert variant="error">{t('customers.error')}</Alert>}
      {customers.data?.items.length === 0 && (
        <EmptyState
          icon={<Users />}
          title={t(search ? 'customers.notFound' : 'customers.empty')}
          action={
            search && (
              <Button variant="outline" onClick={() => goTo('')}>
                {t('customers.clear')}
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
              <CustomerRow key={customer.customerId} customer={customer} />
            ))}
          </ul>
          <Pager
            pageIndex={pageIndex}
            totalPages={customers.data.totalPages}
            onChange={(page) => goTo(search, page)}
          />
        </>
      )}
    </div>
  );
};

/** /account/customers: los clientes del gestor; para el administrador, todos. */
export const Customers = () => (
  <StaffOnly>
    <CustomersList />
  </StaffOnly>
);
