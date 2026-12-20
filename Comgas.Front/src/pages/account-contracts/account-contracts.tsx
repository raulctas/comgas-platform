import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { formatDate } from 'libs/format';
import {
  AccountContract,
  useAccountContracts,
  useLinkAccountContract,
} from 'queries/account-contracts';

import styles from './account-contracts.module.css';
import { CustomerOnly } from './customer-only';

/** /account/contracts: los contratos de la cuenta del cliente y el formulario para añadir uno existente. */
export const AccountContracts = () => (
  <CustomerOnly>
    <AccountContractsPage />
  </CustomerOnly>
);

const AccountContractsPage = () => {
  const { t } = useTranslation();
  usePageTitle(t('accountContracts.title'));
  const contracts = useAccountContracts();

  return (
    <div className={styles.page}>
      <h1>{t('accountContracts.title')}</h1>
      <p className={styles.lead}>{t('accountContracts.lead')}</p>
      {contracts.isError && (
        <Alert variant="error" title={t('accountContracts.loadErrorTitle')}>
          {t('loginPage.error.generic')}
        </Alert>
      )}
      {contracts.data?.length === 0 && (
        <p className={styles.empty}>
          {t('accountContracts.empty')}{' '}
          <Link to={routes.contract}>{t('accountContracts.contractNew')}</Link>
        </p>
      )}
      {contracts.data && contracts.data.length > 0 && (
        <ul className={styles.list}>
          {contracts.data.map((contract) => (
            <ContractCard key={contract.contractNumber} contract={contract} />
          ))}
        </ul>
      )}
      <LinkContractForm />
    </div>
  );
};

const ContractCard = ({ contract }: { contract: AccountContract }) => {
  const { t, i18n } = useTranslation();
  return (
    <li className={styles.card}>
      <div className={styles.cardHeader}>
        <h2>{contract.contractNumber}</h2>
        <span className={`${styles.status} ${styles[contract.status]}`}>
          {t(`accountContracts.status.${contract.status}`)}
        </span>
      </div>
      <dl className={styles.details}>
        <div>
          <dt>{t('accountContracts.segment')}</dt>
          <dd>{t(`contractPage.segment.${contract.segment}.title`)}</dd>
        </div>
        {contract.businessName && (
          <div>
            <dt>{t('accountContracts.business')}</dt>
            <dd>{contract.businessName}</dd>
          </div>
        )}
        <div>
          <dt>{t('accountContracts.holder')}</dt>
          <dd>{contract.holderFullName}</dd>
        </div>
        <div>
          <dt>{t('accountContracts.municipality')}</dt>
          <dd>
            {contract.municipalityName}, {contract.provinceName}
          </dd>
        </div>
        <div>
          <dt>{t('accountContracts.cylinders')}</dt>
          <dd>{contract.heldCylindersQuantity}</dd>
        </div>
        <div>
          <dt>{t('accountContracts.since')}</dt>
          <dd>{formatDate(contract.createdAt, i18n.language)}</dd>
        </div>
      </dl>
    </li>
  );
};

const LinkContractForm = () => {
  const { t } = useTranslation();
  const link = useLinkAccountContract();
  const [contractNumber, setContractNumber] = useState('');
  const [nationalId, setNationalId] = useState('');
  const errorCode = link.error ? ApiError.from(link.error).code : undefined;

  return (
    <section className={styles.linkCard} aria-labelledby="link-contract">
      <h2 id="link-contract">{t('accountContracts.link.title')}</h2>
      <p>{t('accountContracts.link.lead')}</p>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          link.mutate(
            { contractNumber: contractNumber.trim().toUpperCase(), nationalId: nationalId.trim() },
            {
              onSuccess: () => {
                setContractNumber('');
                setNationalId('');
              },
            },
          );
        }}
      >
        <TextField
          label={t('accountContracts.link.number')}
          placeholder="CG-2027-000101-7"
          maxLength={20}
          required
          value={contractNumber}
          onChange={(event) => setContractNumber(event.target.value)}
        />
        <TextField
          label={t('accountContracts.link.nationalId')}
          hint={t('accountContracts.link.nationalIdHint')}
          inputMode="numeric"
          pattern="[0-9]{11}"
          maxLength={11}
          required
          value={nationalId}
          onChange={(event) => setNationalId(event.target.value)}
        />
        {link.isSuccess && (
          <Alert variant="success" title={t('accountContracts.link.doneTitle')}>
            {t('accountContracts.link.done', { number: link.data.contractNumber })}
          </Alert>
        )}
        {link.isError && (
          <Alert variant="error" title={t('accountContracts.link.errorTitle')}>
            {t(
              `accountContracts.link.error.${
                errorCode === 'ContractNotLinkable' || errorCode === 'ContractAlreadyLinked'
                  ? errorCode
                  : 'generic'
              }`,
            )}
          </Alert>
        )}
        <Button type="submit" isLoading={link.isPending}>
          {t('accountContracts.link.submit')}
        </Button>
      </form>
    </section>
  );
};
