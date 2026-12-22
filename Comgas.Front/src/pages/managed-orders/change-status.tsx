import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextareaField } from 'components/textarea-field';
import type {
  ManagedOrder,
  ManagedOrderSummary,
  OrderTargetStatus,
} from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { useChangeOrderStatus } from 'queries/managed-orders';

import styles from './managed-orders.module.css';

/** El límite de la API. */
const NOTE_MAX_LENGTH = 500;

type ChangeStatusProps = {
  order: ManagedOrder | ManagedOrderSummary;
  onChanged?: (status: OrderTargetStatus) => void;
  /** Otra persona lo cambió antes. */
  onConflict?: () => void;
  /** Si se indica, también se puede cerrar antes de elegir un estado. */
  onCancel?: () => void;
};

/**
 * Los estados a los que puede pasar el pedido. Cada cambio se confirma, porque no siempre se puede
 * deshacer; al entrar en una incidencia y al salir de ella hay que explicar por qué.
 */
export const ChangeStatusForm = ({ order, onChanged, onConflict, onCancel }: ChangeStatusProps) => {
  const { t } = useTranslation();
  const [chosen, setChosen] = useState<OrderTargetStatus | null>(null);
  const [note, setNote] = useState('');
  const change = useChangeOrderStatus(order.reservationCode);
  // Si otra persona lo cambió mientras tanto, puede que ese estado ya no toque.
  const target = chosen && order.allowedStatuses.includes(chosen) ? chosen : null;
  const needsNote = target === 'Incident' || order.status === 'Incident';

  const choose = (status: OrderTargetStatus | null) => {
    setChosen(status);
    setNote('');
    change.reset();
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (!target) {
      return;
    }
    // Con mutateAsync se avisa aunque el pedido ya no esté en la lista filtrada al terminar.
    try {
      await change.mutateAsync({
        targetStatus: target,
        note: note.trim() || null,
        rowVersion: order.rowVersion,
      });
      choose(null);
      onChanged?.(target);
    } catch (error) {
      if (ApiError.from(error).status === 409) {
        onConflict?.();
      }
    }
  };

  return (
    <>
      {/* El conflicto lo cuenta la página, porque el pedido puede salir de la lista. */}
      {change.isError && ApiError.from(change.error).status !== 409 && (
        <Alert variant="error">{t('managedOrders.changeStatus.error')}</Alert>
      )}
      {target ? (
        <form className={styles.changeForm} onSubmit={submit}>
          <p>
            {t('managedOrders.changeStatus.confirmText', {
              from: t(`orderStatus.${order.status}`),
              to: t(`orderStatus.${target}`),
            })}
          </p>
          <TextareaField
            label={t(`managedOrders.changeStatus.${needsNote ? 'reason' : 'note'}`)}
            hint={t('managedOrders.changeStatus.noteHint')}
            rows={3}
            maxLength={NOTE_MAX_LENGTH}
            required={needsNote}
            value={note}
            onChange={(event) => setNote(event.target.value)}
          />
          <div className={styles.actions}>
            <Button type="submit" isLoading={change.isPending} disabled={needsNote && !note.trim()}>
              {t('managedOrders.changeStatus.confirm')}
            </Button>
            <Button variant="ghost" disabled={change.isPending} onClick={() => choose(null)}>
              {t('managedOrders.changeStatus.cancel')}
            </Button>
          </div>
        </form>
      ) : (
        <div className={styles.actions}>
          {order.allowedStatuses.map((status) => (
            <Button
              key={status}
              variant={status === 'Incident' ? 'outline' : 'primary'}
              onClick={() => choose(status)}
            >
              {t(`managedOrders.changeStatus.to.${status}`)}
            </Button>
          ))}
          {onCancel && (
            <Button variant="ghost" onClick={onCancel}>
              {t('managedOrders.changeStatus.cancel')}
            </Button>
          )}
        </div>
      )}
    </>
  );
};
