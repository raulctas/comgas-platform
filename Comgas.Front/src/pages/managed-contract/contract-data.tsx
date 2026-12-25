import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import { formatDate } from 'libs/format';
import type { ManagedContract } from 'queries/managed-contracts';

import styles from '../managed-orders/managed-orders.module.css';

/** Los datos del contrato, su cuenta y sus pedidos. */
export const ContractData = ({ contract }: { contract: ManagedContract }) => {
  const { t, i18n } = useTranslation();
  const orders = t('customers.orders', { count: contract.ordersQuantity });
  const open =
    contract.openOrdersQuantity > 0
      ? ` (${t('customers.openOrders', { count: contract.openOrdersQuantity })})`
      : '';
  const rows = [
    [t('contractFields.segment'), t(`contractFields.segments.${contract.segment}`)],
    [
      t('contractFields.business'),
      contract.businessName &&
        [contract.businessName, contract.businessType && t(`businessType.${contract.businessType}`)]
          .filter(Boolean)
          .join(' · '),
    ],
    [t('contractFields.taxId'), contract.taxId],
    [t('contractFields.holder'), contract.holderFullName],
    [t('managedOrders.detail.idShort'), contract.nationalId],
    [
      t('managedOrders.detail.phone'),
      contract.phone && (
        <a key="phone" href={`tel:${contract.phone}`}>
          {contract.phone}
        </a>
      ),
    ],
    [
      t('managedOrders.detail.emailShort'),
      <a key="email" href={`mailto:${contract.email}`}>
        {contract.email}
      </a>,
    ],
    [
      t('managedOrders.detail.address'),
      [
        contract.address,
        contract.municipalityName && `${contract.municipalityName} (${contract.provinceName})`,
      ]
        .filter(Boolean)
        .join(', '),
    ],
    [t('managedContract.account'), contract.accountEmail ?? t('customers.noAccount')],
    [t('managedContract.cylinders'), String(contract.heldCylindersQuantity)],
    [
      t('managedContract.orders'),
      contract.ordersQuantity > 0 ? (
        <Link
          key="orders"
          to={routes.accountOrdersOfContract(
            contract.contractNumber,
            contract.openOrdersQuantity > 0,
          )}
        >
          {orders}
          {open}
        </Link>
      ) : (
        t('customers.noOrders')
      ),
    ],
    [t('contractFields.since'), formatDate(contract.createdAt, i18n.language)],
  ] as const;

  return (
    <dl className={styles.compact}>
      {rows
        .filter(([, value]) => value)
        .map(([label, value]) => (
          <div key={label}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
    </dl>
  );
};
