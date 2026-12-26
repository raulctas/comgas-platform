import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import type { AccountAction } from 'interfaces/people';
import { type PeopleGroup, useAccountAction } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';
import { accountErrorKey } from './account-error';

interface AccountActionsProps {
  group: PeopleGroup;
  userId: string;
  name: string;
  actions: AccountAction[];
  onEdit: () => void;
  /** Al empezar otra acción, para quitar el aviso anterior. */
  onStart: () => void;
  onDone: (action: AccountAction) => void;
}

/** Editar y lo demás que se puede hacer con una cuenta; todo, salvo editar, pide confirmación. */
export const AccountActions = ({
  group,
  userId,
  name,
  actions,
  onEdit,
  onStart,
  onDone,
}: AccountActionsProps) => {
  const { t } = useTranslation();
  const [confirming, setConfirming] = useState<AccountAction | null>(null);
  const run = useAccountAction(group, userId);

  if (confirming) {
    return (
      <div className={styles.changeForm}>
        <p>
          {t([`people.confirm.${group}.${confirming}`, `people.confirm.${confirming}`], { name })}
        </p>
        {run.isError && <Alert variant="error">{t(accountErrorKey(run.error))}</Alert>}
        <div className={styles.actions}>
          <Button
            variant={confirming === 'delete' ? 'danger' : 'primary'}
            isLoading={run.isPending}
            onClick={() => run.mutate(confirming, { onSuccess: () => finish(confirming) })}
          >
            {t(`people.actions.${confirming}`)}
          </Button>
          <Button variant="ghost" disabled={run.isPending} onClick={() => setConfirming(null)}>
            {t('people.cancel')}
          </Button>
        </div>
      </div>
    );
  }

  return (
    <div className={styles.actions}>
      <Button variant="outline" aria-label={t('people.editOf', { name })} onClick={onEdit}>
        {t('people.edit')}
      </Button>
      {actions.map((action) => (
        <Button
          key={action}
          variant="ghost"
          aria-label={`${t(`people.actions.${action}`)}: ${name}`}
          onClick={() => {
            run.reset();
            onStart();
            setConfirming(action);
          }}
        >
          {t(`people.actions.${action}`)}
        </Button>
      ))}
    </div>
  );

  function finish(action: AccountAction) {
    setConfirming(null);
    onDone(action);
  }
};
