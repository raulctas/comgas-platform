import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import { TextareaField } from 'components/textarea-field';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { formatMoney } from 'libs/format';
import { useCurrentUser } from 'queries/accounts';
import { useRefundOrder } from 'queries/managed-orders';

import styles from './managed-orders.module.css';

/** El límite de la API. */
const REASON_MAX_LENGTH = 500;

const EXPLAINED_ERRORS = [
  'RefundNeedsCancellation',
  'PaymentGatewayError',
  'PaymentNotAvailable',
] as const;

const errorKey = (error: ApiError) =>
  EXPLAINED_ERRORS.find((code) => code === error.code) ??
  (error.status === 409 ? 'conflict' : 'general');

/** Importe escrito con coma o con punto y como mucho dos decimales, o null si no vale. */
const parseAmount = (text: string, max: number) => {
  const normalized = text.trim().replace(',', '.');
  const amount = Number(normalized);
  return /^\d+(\.\d{1,2})?$/.test(normalized) && amount > 0 && amount <= max ? amount : null;
};

type RefundFormProps = { order: ManagedOrder; onDone: () => void; onCancel: () => void };

const RefundForm = ({ order, onDone, onCancel }: RefundFormProps) => {
  const { t, i18n } = useTranslation();
  const refund = useRefundOrder(order.reservationCode);
  // De un pedido cancelado se suele devolver todo.
  const [text, setText] = useState(
    order.status === 'Cancelled' ? String(order.refundable.amount) : '',
  );
  const [reason, setReason] = useState('');
  const [showErrors, setShowErrors] = useState(false);
  const max = formatMoney(order.refundable, i18n.language);
  const amount = parseAmount(text, order.refundable.amount);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    if (amount === null || !reason.trim()) return;
    refund.mutate(
      { amount, reason: reason.trim(), rowVersion: order.rowVersion },
      { onSuccess: onDone },
    );
  };

  return (
    <form className={styles.changeForm} onSubmit={submit} noValidate>
      <TextField
        label={t('managedOrders.refund.amount')}
        hint={t('managedOrders.refund.amountHint', { amount: max })}
        required
        inputMode="decimal"
        autoComplete="off"
        value={text}
        error={
          showErrors && amount === null && t('managedOrders.refund.errors.amount', { amount: max })
        }
        onChange={(event) => setText(event.target.value)}
      />
      <TextareaField
        label={t('managedOrders.refund.reason')}
        hint={t('managedOrders.refund.reasonHint')}
        rows={2}
        maxLength={REASON_MAX_LENGTH}
        required
        value={reason}
        error={showErrors && !reason.trim() && t('managedOrders.refund.errors.reason')}
        onChange={(event) => setReason(event.target.value)}
      />
      {refund.error && (
        <Alert variant="error">
          {t(`managedOrders.refund.errors.${errorKey(ApiError.from(refund.error))}`)}
        </Alert>
      )}
      <div className={styles.actions}>
        <Button type="submit" isLoading={refund.isPending}>
          {t('managedOrders.refund.confirm')}
        </Button>
        <Button variant="ghost" disabled={refund.isPending} onClick={onCancel}>
          {t('managedOrders.changeStatus.cancel')}
        </Button>
      </div>
    </form>
  );
};

/** Lo devuelto y lo que falta por devolver. Solo el administrador puede devolver dinero. */
export const OrderRefund = ({ order }: { order: ManagedOrder }) => {
  const { t, i18n } = useTranslation();
  const user = useCurrentUser();
  const [isOpen, setIsOpen] = useState(false);
  const [isDone, setIsDone] = useState(false);
  const isAdministrator = user.data?.role === 'Administrator';
  const canRefund = isAdministrator && order.refundable.amount > 0;
  const isPending = order.status === 'Cancelled' && order.refundable.amount > 0;
  if (order.refunded.amount === 0 && !canRefund && !isPending) return null;

  return (
    <section className={styles.card} aria-labelledby="order-refund">
      <h2 id="order-refund">{t('managedOrders.refund.title')}</h2>
      {order.refunded.amount > 0 && (
        <p>
          {t('managedOrders.refund.refunded')}: {formatMoney(order.refunded, i18n.language)}
        </p>
      )}
      {isDone && <Alert variant="success">{t('managedOrders.refund.done')}</Alert>}
      {isPending && (
        <Alert variant="warning">
          {t(`managedOrders.refund.${isAdministrator ? 'pending' : 'pendingManager'}`, {
            amount: formatMoney(order.refundable, i18n.language),
          })}
        </Alert>
      )}
      {canRefund && isOpen && (
        <RefundForm
          order={order}
          onCancel={() => setIsOpen(false)}
          onDone={() => {
            setIsOpen(false);
            setIsDone(true);
          }}
        />
      )}
      {canRefund && !isOpen && (
        <div className={styles.actions}>
          <Button
            variant={isPending ? 'primary' : 'outline'}
            onClick={() => {
              setIsDone(false);
              setIsOpen(true);
            }}
          >
            {t('managedOrders.refund.open')}
          </Button>
        </div>
      )}
    </section>
  );
};
