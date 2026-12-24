import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { TextField } from 'components/text-field';
import type { ManagedOrder, PickupVerification } from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { type PickupCredentials, useDeliverOrder } from 'queries/managed-orders';

import styles from './deliver-order.module.css';

/** Los límites de la API. */
const GROSS_WEIGHT = { min: 5, max: 40 };
const TARE_WEIGHT = { min: 5, max: 30 };

/** Lo que explica por qué no se puede entregar; el resto es un fallo general. */
const EXPLAINED_ERRORS = [
  'CylinderTareRequired',
  'CylinderUnderweight',
  'CylinderHeldByAnotherContract',
  'DeliveredCylinderMismatch',
  'ReturnedCylinderMismatch',
];

type CylinderInput = { serialNumber: string; grossWeight: string; tareWeight: string };

/** Peso escrito con coma o con punto, o null si no es un número dentro de los límites. */
const parseWeight = (text: string, { min, max }: { min: number; max: number }) => {
  const weight = Number(text.trim().replace(',', '.'));
  return text.trim() && weight >= min && weight <= max ? weight : null;
};

type DeliveryFormProps = {
  verification: PickupVerification;
  credentials: PickupCredentials;
  onDelivered: (order: ManagedOrder) => void;
  /** El pedido ha cambiado mientras tanto: hay que volver a comprobar el código. */
  onOutdated: () => void;
  onCancel: () => void;
};

/** Quién recoge, los cilindros que se lleva y los vacíos que deja. */
export const DeliveryForm = ({
  verification,
  credentials,
  onDelivered,
  onOutdated,
  onCancel,
}: DeliveryFormProps) => {
  const { t } = useTranslation();
  const { order, cylindersToDeliver, cylindersToReturn, heldCylinders } = verification;
  const deliver = useDeliverOrder(order.reservationCode);
  const [cylinders, setCylinders] = useState<CylinderInput[]>(() =>
    Array.from({ length: cylindersToDeliver }, () => ({
      serialNumber: '',
      grossWeight: '',
      tareWeight: '',
    })),
  );
  // Si solo puede traer esos, ya salen marcados.
  const [returned, setReturned] = useState<string[]>(
    heldCylinders.length === cylindersToReturn ? heldCylinders : [],
  );
  const [isChecked, setIsChecked] = useState(false);
  const [showErrors, setShowErrors] = useState(false);

  const change = (index: number, value: Partial<CylinderInput>) =>
    setCylinders((current) =>
      current.map((cylinder, item) => (item === index ? { ...cylinder, ...value } : cylinder)),
    );
  const errorsOf = (cylinder: CylinderInput) => ({
    serialNumber: !cylinder.serialNumber.trim() && t('deliverOrder.errors.serial'),
    grossWeight:
      parseWeight(cylinder.grossWeight, GROSS_WEIGHT) === null &&
      t('deliverOrder.errors.weight', GROSS_WEIGHT),
    tareWeight:
      cylinder.tareWeight.trim() !== '' &&
      parseWeight(cylinder.tareWeight, TARE_WEIGHT) === null &&
      t('deliverOrder.errors.weight', TARE_WEIGHT),
  });
  const isReturnedWrong = returned.length !== cylindersToReturn;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    const hasErrors = cylinders.some((cylinder) => Object.values(errorsOf(cylinder)).some(Boolean));
    if (hasErrors || isReturnedWrong || !isChecked) return;
    try {
      onDelivered(
        await deliver.mutateAsync({
          ...credentials,
          deliveredCylinders: cylinders.map((cylinder) => ({
            serialNumber: cylinder.serialNumber.trim(),
            grossWeightKilograms: parseWeight(cylinder.grossWeight, GROSS_WEIGHT) ?? 0,
            tareWeightKilograms: parseWeight(cylinder.tareWeight, TARE_WEIGHT),
          })),
          returnedCylinderSerialNumbers: returned,
          checksConfirmed: true,
          rowVersion: order.rowVersion,
        }),
      );
    } catch (error) {
      const { status, code } = ApiError.from(error);
      if (status === 409 && !EXPLAINED_ERRORS.includes(code ?? '')) onOutdated();
    }
  };

  const failure = deliver.error ? ApiError.from(deliver.error) : null;
  const failureKey = EXPLAINED_ERRORS.includes(failure?.code ?? '') ? failure?.code : 'general';

  return (
    <form className={styles.form} onSubmit={submit} noValidate>
      <section className={styles.card} aria-labelledby="deliver-person">
        <h2 id="deliver-person">{t('deliverOrder.person')}</h2>
        <dl className={styles.person}>
          <div>
            <dt>{t('deliverOrder.name')}</dt>
            <dd>{order.pickupPerson.fullName}</dd>
          </div>
          <div>
            <dt>{t('deliverOrder.nationalId')}</dt>
            <dd>{order.pickupPerson.nationalId}</dd>
          </div>
        </dl>
        <p>{t('deliverOrder.personHint')}</p>
        <h3>{t('deliverOrder.products')}</h3>
        <ul className={styles.products}>
          {order.lines.map((line) => (
            <li key={line.slug}>
              {line.quantity} × {t(`products.items.${line.slug}.name`)}
            </li>
          ))}
        </ul>
      </section>

      {cylinders.length > 0 && (
        <section className={styles.card} aria-labelledby="deliver-cylinders">
          <h2 id="deliver-cylinders">{t('deliverOrder.cylinders')}</h2>
          <p>{t('deliverOrder.cylindersHint')}</p>
          {cylinders.map((cylinder, index) => {
            const errors = showErrors ? errorsOf(cylinder) : null;
            return (
              // La lista no cambia de tamaño ni de orden.
              <fieldset key={index} className={styles.cylinder}>
                <legend>{t('deliverOrder.cylinder', { number: index + 1 })}</legend>
                <TextField
                  label={t('deliverOrder.serial')}
                  required
                  maxLength={30}
                  autoCapitalize="characters"
                  autoComplete="off"
                  value={cylinder.serialNumber}
                  error={errors?.serialNumber}
                  onChange={(event) => change(index, { serialNumber: event.target.value })}
                />
                <TextField
                  label={t('deliverOrder.grossWeight')}
                  hint={t('deliverOrder.grossWeightHint')}
                  required
                  inputMode="decimal"
                  autoComplete="off"
                  value={cylinder.grossWeight}
                  error={errors?.grossWeight}
                  onChange={(event) => change(index, { grossWeight: event.target.value })}
                />
                <TextField
                  label={t('deliverOrder.tareWeight')}
                  hint={t('deliverOrder.tareWeightHint')}
                  inputMode="decimal"
                  autoComplete="off"
                  value={cylinder.tareWeight}
                  error={errors?.tareWeight}
                  onChange={(event) => change(index, { tareWeight: event.target.value })}
                />
              </fieldset>
            );
          })}
        </section>
      )}

      {cylindersToReturn > 0 && (
        <section className={styles.card} aria-labelledby="deliver-returned">
          <h2 id="deliver-returned">{t('deliverOrder.returned')}</h2>
          <p>{t('deliverOrder.returnedHint', { count: cylindersToReturn })}</p>
          {showErrors && isReturnedWrong && (
            <Alert variant="error">
              {t('deliverOrder.errors.returned', { count: cylindersToReturn })}
            </Alert>
          )}
          {heldCylinders.map((serialNumber) => (
            <CheckboxField
              key={serialNumber}
              label={serialNumber}
              checked={returned.includes(serialNumber)}
              onChange={(event) =>
                setReturned((current) =>
                  event.target.checked
                    ? [...current, serialNumber]
                    : current.filter((item) => item !== serialNumber),
                )
              }
            />
          ))}
        </section>
      )}

      <section className={styles.card}>
        <CheckboxField
          label={t(cylinders.length > 0 ? 'deliverOrder.checks' : 'deliverOrder.checksId')}
          checked={isChecked}
          error={showErrors && !isChecked && t('deliverOrder.errors.checks')}
          onChange={(event) => setIsChecked(event.target.checked)}
        />
        {failure && (
          <Alert variant="error">
            {t(`deliverOrder.errors.${failureKey}`, {
              serial: failure.details.serialNumber,
              count: cylindersToReturn,
            })}
          </Alert>
        )}
        <div className={styles.actions}>
          <Button type="submit" size="lg" isLoading={deliver.isPending}>
            {t('deliverOrder.confirm')}
          </Button>
          <Button variant="ghost" size="lg" disabled={deliver.isPending} onClick={onCancel}>
            {t('deliverOrder.cancel')}
          </Button>
        </div>
      </section>
    </form>
  );
};
