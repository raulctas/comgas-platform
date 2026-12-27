import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import {
  CylinderFields,
  type CylinderInput,
  EMPTY_CYLINDER,
  hasCylinderErrors,
  toDeliveredCylinder,
} from 'components/cylinder-fields';
import type { ManagedOrder, PickupVerification } from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { type PickupCredentials, useDeliverOrder } from 'queries/managed-orders';

import { localized } from 'libs/format';
import { type Collector, toCollector } from './collector';
import { CollectorSection } from './collector-section';
import styles from './deliver-order.module.css';

/** Lo que explica por qué no se puede entregar; el resto es un fallo general. */
const EXPLAINED_ERRORS = [
  'CylinderTareRequired',
  'CylinderUnderweight',
  'CylinderHeldByAnotherContract',
  'DeliveredCylinderMismatch',
  'ReturnedCylinderMismatch',
];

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
  const { t, i18n } = useTranslation();
  const { order, cylindersToDeliver, cylindersToReturn, heldCylinders } = verification;
  const deliver = useDeliverOrder(order.reservationCode);
  const [cylinders, setCylinders] = useState<CylinderInput[]>(() =>
    Array.from({ length: cylindersToDeliver }, () => EMPTY_CYLINDER),
  );
  // Si solo puede traer esos, ya salen marcados.
  const [returned, setReturned] = useState<string[]>(
    heldCylinders.length === cylindersToReturn ? heldCylinders : [],
  );
  const [isChecked, setIsChecked] = useState(false);
  const [collector, setCollector] = useState<Collector>({
    type: 'known',
    person: order.messenger ?? order.pickupPerson,
  });
  const [showErrors, setShowErrors] = useState(false);

  const change = (index: number, value: CylinderInput) =>
    setCylinders((current) => current.map((cylinder, item) => (item === index ? value : cylinder)));
  const isReturnedWrong = returned.length !== cylindersToReturn;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    const hasErrors = cylinders.some((cylinder) => hasCylinderErrors(cylinder, t));
    const collectedBy = toCollector(collector);
    if (hasErrors || isReturnedWrong || !isChecked || !collectedBy) return;
    try {
      onDelivered(
        await deliver.mutateAsync({
          ...credentials,
          collector: collectedBy,
          deliveredCylinders: cylinders.map(toDeliveredCylinder),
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
      {order.isTest && <Alert variant="warning">{t('managedOrders.test.notice')}</Alert>}
      <section className={styles.card}>
        <CollectorSection
          order={order}
          value={collector}
          showErrors={showErrors}
          onChange={setCollector}
        />
        <h3>{t('deliverOrder.products')}</h3>
        <ul className={styles.products}>
          {order.lines.map((line) => (
            <li key={line.slug}>
              {line.quantity} × {localized(line.name, i18n.language)}
            </li>
          ))}
        </ul>
      </section>

      {cylinders.length > 0 && (
        <section className={styles.card} aria-labelledby="deliver-cylinders">
          <h2 id="deliver-cylinders">{t('deliverOrder.cylinders')}</h2>
          <p>{t('deliverOrder.cylindersHint')}</p>
          {cylinders.map((cylinder, index) => (
            // La lista no cambia de tamaño ni de orden.
            <fieldset key={index} className={styles.cylinder}>
              <legend>{t('deliverOrder.cylinder', { number: index + 1 })}</legend>
              <CylinderFields
                value={cylinder}
                onChange={(value) => change(index, value)}
                showErrors={showErrors}
              />
            </fieldset>
          ))}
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
        <p>{t('deliverOrder.reminder')}</p>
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
