import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import {
  CylinderFields,
  EMPTY_CYLINDER,
  hasCylinderErrors,
  toDeliveredCylinder,
} from 'components/cylinder-fields';
import { SelectField } from 'components/select-field';
import { TextareaField } from 'components/textarea-field';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { useReplaceCylinder } from 'queries/managed-orders';

import styles from './managed-orders.module.css';

/** El límite de la API. */
const REASON_MAX_LENGTH = 500;

const EXPLAINED_ERRORS = [
  'CylinderTareRequired',
  'CylinderUnderweight',
  'CylinderHeldByAnotherContract',
];

type ReplaceFormProps = { order: ManagedOrder; onDone: () => void; onCancel: () => void };

const ReplaceForm = ({ order, onDone, onCancel }: ReplaceFormProps) => {
  const { t } = useTranslation();
  const replace = useReplaceCylinder(order.reservationCode);
  const serials = order.replaceableCylinders;
  const [returned, setReturned] = useState(serials.length === 1 ? serials[0] : '');
  const [cylinder, setCylinder] = useState(EMPTY_CYLINDER);
  const [reason, setReason] = useState('');
  const [showErrors, setShowErrors] = useState(false);
  const required = (value: string, error: string) =>
    showErrors && !value.trim() && t(`managedOrders.cylinders.errors.${error}`);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    if (!returned || !reason.trim() || hasCylinderErrors(cylinder, t)) return;
    replace.mutate(
      {
        returnedSerialNumber: returned,
        deliveredCylinder: toDeliveredCylinder(cylinder),
        reason: reason.trim(),
        rowVersion: order.rowVersion,
      },
      { onSuccess: onDone },
    );
  };

  const failure = replace.error ? ApiError.from(replace.error) : null;
  const isExplained = EXPLAINED_ERRORS.includes(failure?.code ?? '');
  const otherError = failure?.status === 409 ? 'outdated' : 'general';

  return (
    <form className={styles.changeForm} onSubmit={submit} noValidate>
      <SelectField
        label={t('managedOrders.cylinders.returned')}
        required
        value={returned}
        error={required(returned, 'returned')}
        onChange={(event) => setReturned(event.target.value)}
        placeholder={t('managedOrders.cylinders.choose')}
        options={serials.map((serial) => ({ value: serial, label: serial }))}
      />
      <h3>{t('managedOrders.cylinders.new')}</h3>
      <CylinderFields value={cylinder} onChange={setCylinder} showErrors={showErrors} />
      <TextareaField
        label={t('managedOrders.cylinders.reason')}
        hint={t('managedOrders.cylinders.reasonHint')}
        rows={2}
        maxLength={REASON_MAX_LENGTH}
        required
        value={reason}
        error={required(reason, 'reason')}
        onChange={(event) => setReason(event.target.value)}
      />
      {failure && (
        <Alert variant="error">
          {isExplained
            ? t(`deliverOrder.errors.${failure.code}`, { serial: failure.details.serialNumber })
            : t(`managedOrders.cylinders.errors.${otherError}`)}
        </Alert>
      )}
      <div className={styles.actions}>
        <Button type="submit" isLoading={replace.isPending}>
          {t('managedOrders.cylinders.confirm')}
        </Button>
        <Button variant="ghost" disabled={replace.isPending} onClick={onCancel}>
          {t('managedOrders.changeStatus.cancel')}
        </Button>
      </div>
    </form>
  );
};

/** Los cilindros de un pedido entregado que el cliente todavía tiene, y cambiar uno que ha salido mal. */
export const OrderCylinders = ({
  order,
  canManage,
}: {
  order: ManagedOrder;
  canManage: boolean;
}) => {
  const { t } = useTranslation();
  const [isReplacing, setIsReplacing] = useState(false);
  const [isDone, setIsDone] = useState(false);
  if (order.replaceableCylinders.length === 0) return null;

  return (
    <section className={styles.card} aria-labelledby="order-cylinders">
      <h2 id="order-cylinders">{t('managedOrders.cylinders.title')}</h2>
      <p>{order.replaceableCylinders.join(', ')}</p>
      {isDone && <Alert variant="success">{t('managedOrders.cylinders.done')}</Alert>}
      {isReplacing ? (
        <ReplaceForm
          order={order}
          onCancel={() => setIsReplacing(false)}
          onDone={() => {
            setIsReplacing(false);
            setIsDone(true);
          }}
        />
      ) : (
        canManage && (
          <div className={styles.actions}>
            <Button
              variant="outline"
              onClick={() => {
                setIsDone(false);
                setIsReplacing(true);
              }}
            >
              {t('managedOrders.cylinders.replace')}
            </Button>
          </div>
        )
      )}
    </section>
  );
};
