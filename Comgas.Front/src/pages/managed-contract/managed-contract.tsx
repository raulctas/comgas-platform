import { useState } from 'react';
import { ArrowLeft } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { formatDateTime } from 'libs/format';
import { StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import {
  type ManagedContract as ManagedContractDto,
  useManagedContract,
} from 'queries/managed-contracts';

import { ContractData } from './contract-data';
import { ContractForm } from './contract-form';
import { ContractStatus } from './contract-status';

import styles from '../managed-orders/managed-orders.module.css';

const TONE = { Active: styles.ready, Suspended: styles.problem, Terminated: styles.closed };

const Changes = ({ changes }: { changes: ManagedContractDto['changes'] }) => {
  const { t, i18n } = useTranslation();
  if (changes.length === 0) {
    return <p className={styles.muted}>{t('managedContract.noChanges')}</p>;
  }
  return (
    <ol className={styles.timeline}>
      {changes.map((change) => (
        <li key={change.contractChangeId}>
          <time dateTime={change.changedAt}>{formatDateTime(change.changedAt, i18n.language)}</time>
          <span>
            {change.statusTo
              ? t(`managedContract.changedTo.${change.statusTo}`)
              : t('managedContract.corrected', {
                  fields: new Intl.ListFormat(i18n.language).format(
                    change.changedFields.map((field) => t(`managedContract.fields.${field}`)),
                  ),
                })}
            {` — ${change.note}`}
          </span>
          {change.authorName && (
            <span className={styles.author}>
              {t('managedOrders.detail.by', { name: change.authorName })}
            </span>
          )}
        </li>
      ))}
    </ol>
  );
};

const ContractDetail = ({ contractNumber }: { contractNumber: string }) => {
  const { t } = useTranslation();
  const title = t('managedContract.title', { number: contractNumber });
  usePageTitle(title);
  const { data: contract, isPending, error } = useManagedContract(contractNumber);
  /** La dirección solo la consulta. */
  const canChange = useCurrentUser().data?.role !== 'AdministrativeDirector';
  const [isEditing, setIsEditing] = useState(false);
  const [isSaved, setIsSaved] = useState(false);

  return (
    <div className={styles.page}>
      <Link to={routes.accountCustomers} className={styles.back}>
        <ArrowLeft aria-hidden="true" />
        {t('managedContract.back')}
      </Link>
      {isPending && <PageLoader label={t('managedContract.loading')} />}
      {!contract && error && (
        <Alert variant="error">
          {t(`managedContract.${ApiError.from(error).status === 404 ? 'notFound' : 'error'}`)}
        </Alert>
      )}
      {contract && (
        <>
          <header className={styles.detailHeader}>
            <h1>{title}</h1>
            <span className={`${styles.status} ${TONE[contract.status]}`}>
              {t(`contractStatus.${contract.status}`)}
            </span>
          </header>
          <div className={styles.layout}>
            <div className={styles.statusArea}>
              <section className={styles.card} aria-labelledby="contract-status">
                <h2 id="contract-status">{t('managedContract.status.title')}</h2>
                <ContractStatus contract={contract} canChange={canChange} />
              </section>
            </div>
            <div className={styles.main}>
              <section className={styles.card} aria-labelledby="contract-data">
                <h2 id="contract-data">{t('managedContract.data')}</h2>
                {isSaved && <Alert variant="success">{t('managedContract.saved')}</Alert>}
                {isEditing ? (
                  <ContractForm
                    contract={contract}
                    onSaved={() => {
                      setIsSaved(true);
                      setIsEditing(false);
                    }}
                    onCancel={() => setIsEditing(false)}
                  />
                ) : (
                  <>
                    <ContractData contract={contract} />
                    {canChange && contract.status !== 'Terminated' && (
                      <div className={styles.actions}>
                        <Button
                          variant="outline"
                          onClick={() => {
                            setIsSaved(false);
                            setIsEditing(true);
                          }}
                        >
                          {t('managedContract.edit')}
                        </Button>
                      </div>
                    )}
                  </>
                )}
              </section>
              <section className={styles.card} aria-labelledby="contract-changes">
                <h2 id="contract-changes">{t('managedContract.changes')}</h2>
                <Changes changes={contract.changes} />
              </section>
            </div>
          </div>
        </>
      )}
    </div>
  );
};

/** /account/customers/contracts/{number}: la ficha de un contrato (la dirección solo la consulta). */
export const ManagedContract = () => {
  const { contractNumber = '' } = useParams();
  return (
    <StaffOnly roles={['Manager', 'Administrator', 'AdministrativeDirector']}>
      <ContractDetail contractNumber={contractNumber} />
    </StaffOnly>
  );
};
