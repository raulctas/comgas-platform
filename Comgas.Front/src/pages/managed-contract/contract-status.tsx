import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextareaField } from 'components/textarea-field';
import { ApiError } from 'libs/api/api-error';
import { type ManagedContract, useChangeContractStatus } from 'queries/managed-contracts';

import styles from '../managed-orders/managed-orders.module.css';

/** Cómo está y, si se puede cambiar, suspender o reactivar con el motivo. Uno de baja ya no cambia. */
export const ContractStatus = ({
  contract,
  canChange,
}: {
  contract: ManagedContract;
  canChange: boolean;
}) => {
  const { t } = useTranslation();
  const [isOpen, setIsOpen] = useState(false);
  const [missingReason, setMissingReason] = useState(false);
  const change = useChangeContractStatus(contract.contractNumber);
  const action = contract.status === 'Active' ? 'suspend' : 'reactivate';

  if (contract.status === 'Terminated') {
    return <p>{t('managedContract.status.terminated')}</p>;
  }

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const reason = String(new FormData(event.currentTarget).get('reason')).trim();
    setMissingReason(!reason);
    if (reason) {
      change.mutate(
        {
          targetStatus: action === 'suspend' ? 'Suspended' : 'Active',
          reason,
          rowVersion: contract.rowVersion,
        },
        { onSuccess: () => setIsOpen(false) },
      );
    }
  };

  return (
    <>
      <p>{t(`managedContract.status.${contract.status}`)}</p>
      {canChange && !isOpen && (
        <div className={styles.actions}>
          <Button
            variant="outline"
            onClick={() => {
              change.reset();
              setMissingReason(false);
              setIsOpen(true);
            }}
          >
            {t(`managedContract.status.${action}`)}
          </Button>
        </div>
      )}
      {isOpen && (
        <form className={styles.changeForm} noValidate onSubmit={submit}>
          <p>{t(`managedContract.status.${action}Confirm`)}</p>
          <TextareaField
            label={t('managedContract.status.reason')}
            name="reason"
            rows={3}
            maxLength={500}
            required
            error={missingReason && t('managedContract.status.reasonRequired')}
          />
          {change.isError && (
            <Alert variant="error">
              {t(
                `managedContract.${ApiError.from(change.error).status === 409 ? 'conflict' : 'saveError'}`,
              )}
            </Alert>
          )}
          <div className={styles.actions}>
            <Button type="submit" isLoading={change.isPending}>
              {t(`managedContract.status.${action}`)}
            </Button>
            <Button variant="ghost" disabled={change.isPending} onClick={() => setIsOpen(false)}>
              {t('managedPoints.cancel')}
            </Button>
          </div>
        </form>
      )}
    </>
  );
};
