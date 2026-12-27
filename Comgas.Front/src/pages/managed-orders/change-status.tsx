import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { panelStyles } from 'components/panel';
import { TextareaField } from 'components/textarea-field';
import type {
  ManagedOrder,
  ManagedOrderSummary,
  OrderTargetStatus,
} from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { useChangeOrderStatus } from 'queries/managed-orders';

/** El límite de la API. */
const NOTE_MAX_LENGTH = 500;

type Order = ManagedOrder | ManagedOrderSummary;

type StatusButtonsProps = {
  order: Order;
  onChoose: (status: OrderTargetStatus) => void;
  /** Nombre accesible, donde hay botones de varios pedidos. */
  labelFor?: (action: string) => string;
};

/** Un botón por cada estado al que puede pasar el pedido. */
export const StatusButtons = ({ order, onChoose, labelFor }: StatusButtonsProps) => {
  const { t } = useTranslation();
  return order.allowedStatuses.map((status) => {
    const text = t(`managedOrders.changeStatus.to.${status}`);
    return (
      <Button
        key={status}
        variant={status === 'Incident' ? 'outline' : 'primary'}
        aria-label={labelFor?.(text)}
        onClick={() => onChoose(status)}
      >
        {text}
      </Button>
    );
  });
};

type ConfirmStatusProps = {
  order: Order;
  target: OrderTargetStatus;
  onChanged: () => void;
  /** Otra persona lo cambió antes. Lo cuenta la página, porque el pedido puede salir de la lista. */
  onConflict: () => void;
  onCancel: () => void;
};

/**
 * Cada cambio se confirma, porque no siempre se puede deshacer; al entrar en una incidencia y al
 * salir de ella hay que explicar por qué.
 */
export const ConfirmStatusForm = ({
  order,
  target,
  onChanged,
  onConflict,
  onCancel,
}: ConfirmStatusProps) => {
  const { t } = useTranslation();
  const [note, setNote] = useState('');
  const [hasFailed, setHasFailed] = useState(false);
  const change = useChangeOrderStatus(order.reservationCode);
  const needsNote = target === 'Incident' || order.status === 'Incident';

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setHasFailed(false);
    // Con mutateAsync se avisa aunque el pedido ya no esté en la lista filtrada al terminar.
    try {
      await change.mutateAsync({
        targetStatus: target,
        note: note.trim() || null,
        rowVersion: order.rowVersion,
      });
      onChanged();
    } catch (error) {
      if (ApiError.from(error).status === 409) {
        onConflict();
      } else {
        setHasFailed(true);
      }
    }
  };

  return (
    <form className={panelStyles.form} onSubmit={submit}>
      {hasFailed && <Alert variant="error">{t('managedOrders.changeStatus.error')}</Alert>}
      <p>
        {t('managedOrders.changeStatus.confirmText', {
          from: t(`orderStatus.${order.status}`),
          to: t(`orderStatus.${target}`),
        })}
      </p>
      <TextareaField
        label={t(`managedOrders.changeStatus.${needsNote ? 'reason' : 'note'}`)}
        hint={t('managedOrders.changeStatus.noteHint')}
        rows={2}
        maxLength={NOTE_MAX_LENGTH}
        required={needsNote}
        value={note}
        onChange={(event) => setNote(event.target.value)}
      />
      <div className={panelStyles.actions}>
        <Button type="submit" isLoading={change.isPending} disabled={needsNote && !note.trim()}>
          {t('managedOrders.changeStatus.confirm')}
        </Button>
        <Button variant="ghost" disabled={change.isPending} onClick={onCancel}>
          {t('managedOrders.changeStatus.cancel')}
        </Button>
      </div>
    </form>
  );
};

type ChangeStatusProps = {
  order: Order;
  onChanged: () => void;
  onConflict: () => void;
};

/** En la ficha: los estados a los que puede pasar el pedido y la confirmación del elegido. */
export const ChangeStatusForm = ({ order, onChanged, onConflict }: ChangeStatusProps) => {
  const [chosen, setChosen] = useState<OrderTargetStatus | null>(null);

  // Si otra persona lo cambió mientras tanto, puede que ese estado ya no toque.
  return chosen && order.allowedStatuses.includes(chosen) ? (
    <ConfirmStatusForm
      order={order}
      target={chosen}
      onCancel={() => setChosen(null)}
      onChanged={() => {
        setChosen(null);
        onChanged();
      }}
      onConflict={() => {
        setChosen(null);
        onConflict();
      }}
    />
  ) : (
    <div className={panelStyles.actions}>
      <StatusButtons order={order} onChoose={setChosen} />
    </div>
  );
};
