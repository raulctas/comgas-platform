import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextareaField } from 'components/textarea-field';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { useCancelOrder } from 'queries/managed-orders';

import styles from './managed-orders.module.css';

/** El límite de la API. */
const REASON_MAX_LENGTH = 500;

/** Cancelar un pedido sin entregar, con confirmación y motivo. */
export const CancelOrder = ({ order }: { order: ManagedOrder }) => {
  const { t } = useTranslation();
  const [isOpen, setIsOpen] = useState(false);
  const [reason, setReason] = useState('');
  const cancel = useCancelOrder(order.reservationCode);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    cancel.mutate({ reason: reason.trim(), rowVersion: order.rowVersion });
  };

  if (!isOpen) {
    return (
      <div className={styles.actions}>
        <Button variant="ghost" onClick={() => setIsOpen(true)}>
          {t('managedOrders.cancelOrder.open')}
        </Button>
      </div>
    );
  }

  return (
    <section className={styles.card} aria-labelledby="cancel-order">
      <h2 id="cancel-order">{t('managedOrders.cancelOrder.title')}</h2>
      <form className={styles.changeForm} onSubmit={submit}>
        <p>{t(`managedOrders.cancelOrder.${order.paidAt ? 'textPaid' : 'text'}`)}</p>
        <TextareaField
          label={t('managedOrders.cancelOrder.reason')}
          hint={t('managedOrders.cancelOrder.reasonHint')}
          rows={2}
          maxLength={REASON_MAX_LENGTH}
          required
          value={reason}
          onChange={(event) => setReason(event.target.value)}
        />
        {cancel.isError && (
          <Alert variant="error">
            {t(
              `managedOrders.cancelOrder.${
                ApiError.from(cancel.error).status === 409 ? 'conflict' : 'error'
              }`,
            )}
          </Alert>
        )}
        <div className={styles.actions}>
          <Button type="submit" isLoading={cancel.isPending} disabled={!reason.trim()}>
            {t('managedOrders.cancelOrder.confirm')}
          </Button>
          <Button variant="ghost" disabled={cancel.isPending} onClick={() => setIsOpen(false)}>
            {t('managedOrders.cancelOrder.back')}
          </Button>
        </div>
      </form>
    </section>
  );
};
