import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { Badge, PanelLog, PanelPage, PanelSection, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import {
  type ManagedContract as ManagedContractDto,
  useManagedContract,
} from 'queries/managed-contracts';

import { ContractData } from './contract-data';
import { ContractForm } from './contract-form';
import { ContractStatus } from './contract-status';

const TONES = { Active: 'success', Suspended: 'error', Terminated: 'neutral' } as const;

const Changes = ({ changes }: { changes: ManagedContractDto['changes'] }) => {
  const { t, i18n } = useTranslation();
  if (changes.length === 0) {
    return <p className={panelStyles.meta}>{t('managedContract.noChanges')}</p>;
  }
  return (
    <PanelLog
      entries={changes.map((change) => ({
        id: String(change.contractChangeId),
        at: change.changedAt,
        author: change.authorName,
        text: `${
          change.statusTo
            ? t(`managedContract.changedTo.${change.statusTo}`)
            : t('managedContract.corrected', {
                fields: new Intl.ListFormat(i18n.language).format(
                  change.changedFields.map((field) => t(`managedContract.fields.${field}`)),
                ),
              })
        }: ${change.note}`,
      }))}
    />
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
    <PanelPage
      title={title}
      back={{ to: routes.accountCustomers, label: t('managedContract.back') }}
      badges={
        contract && (
          <Badge tone={TONES[contract.status]}>{t(`contractStatus.${contract.status}`)}</Badge>
        )
      }
    >
      {isPending && <PageLoader label={t('managedContract.loading')} />}
      {!contract && error && (
        <Alert variant="error">
          {t(`managedContract.${ApiError.from(error).status === 404 ? 'notFound' : 'error'}`)}
        </Alert>
      )}
      {contract && (
        <>
          <div className={panelStyles.layout}>
            <div className={panelStyles.statusArea}>
              <PanelSection title={t('managedContract.status.title')}>
                <ContractStatus contract={contract} canChange={canChange} />
              </PanelSection>
            </div>
            <div className={panelStyles.main}>
              <PanelSection title={t('managedContract.data')}>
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
                      <div className={panelStyles.actions}>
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
              </PanelSection>
              <PanelSection title={t('managedContract.changes')}>
                <Changes changes={contract.changes} />
              </PanelSection>
            </div>
          </div>
        </>
      )}
    </PanelPage>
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
