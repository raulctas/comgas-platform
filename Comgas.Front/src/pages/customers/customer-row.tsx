import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import type { AccountAction, Customer, CustomerContract, CustomerStatus } from 'interfaces/people';
import { phoneHref } from 'libs/format';
import { AccountActions } from 'pages/people';

import styles from '../managed-orders/managed-orders.module.css';
import { CustomerForm } from './customer-form';

const STATUS_STYLES: Record<CustomerStatus, string> = {
  Active: styles.ready,
  Unconfirmed: styles.pending,
  Invited: styles.active,
  Blocked: styles.problem,
  WithoutAccount: styles.closed,
};

const ACTIONS: Record<CustomerStatus, AccountAction[]> = {
  Active: ['block', 'delete'],
  Unconfirmed: ['confirmEmail', 'block', 'delete'],
  Invited: ['resendInvitation', 'block', 'delete'],
  Blocked: ['unblock', 'delete'],
  WithoutAccount: [],
};

/** Un contrato y sus pedidos; el enlace los abre en la pestaña donde están. */
const ContractLine = ({
  contract,
  pickupPointId,
}: {
  contract: CustomerContract;
  pickupPointId: string;
}) => {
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
        <Link
          to={routes.accountOrdersOfContract(
            contract.contractNumber,
            contract.openOrders > 0,
            pickupPointId,
          )}
        >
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

/** Un cliente; el administrador, además, gestiona su cuenta. */
export const CustomerRow = ({
  customer,
  canManage,
  pickupPointId,
  onNotice,
}: {
  customer: Customer;
  canManage: boolean;
  /** El punto por el que se filtra: solo se cuentan los pedidos de ahí. */
  pickupPointId: string;
  onNotice: (text: string | null) => void;
}) => {
  const { t } = useTranslation();
  const [isEditing, setIsEditing] = useState(false);
  const { status, fullName: name } = customer;

  return (
    <li className={`${styles.row} ${styles.product}`}>
      <div className={styles.person}>
        <div className={styles.rowMain}>
          <strong className={styles.holder}>{name}</strong>
          <span className={styles.contact}>
            {customer.phone && <a href={phoneHref(customer.phone)}>{customer.phone}</a>}
            <a href={`mailto:${customer.email}`}>{customer.email}</a>
          </span>
          {customer.contracts.length > 0 ? (
            <ul className={styles.contracts}>
              {customer.contracts.map((contract) => (
                <ContractLine
                  key={contract.contractNumber}
                  contract={contract}
                  pickupPointId={pickupPointId}
                />
              ))}
            </ul>
          ) : (
            <span className={styles.muted}>{t('customers.noContract')}</span>
          )}
        </div>
        <span className={`${styles.status} ${STATUS_STYLES[status]}`}>
          {t(`customers.status.${status}`)}
        </span>
      </div>
      {canManage &&
        status !== 'WithoutAccount' &&
        (isEditing ? (
          <CustomerForm
            customer={customer}
            onClose={() => setIsEditing(false)}
            onSaved={(saved) => {
              setIsEditing(false);
              onNotice(t('people.saved', { name: saved }));
            }}
          />
        ) : (
          <AccountActions
            group="customers"
            userId={customer.customerId}
            name={name}
            actions={ACTIONS[status]}
            onEdit={() => {
              onNotice(null);
              setIsEditing(true);
            }}
            onStart={() => onNotice(null)}
            onDone={(action) => onNotice(t(`people.done.${action}`, { name }))}
          />
        ))}
    </li>
  );
};
