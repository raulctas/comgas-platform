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

const PersonId = ({ person }: { person: ManagedOrder['pickupPerson'] }) => {
  const { t } = useTranslation();
  return (
    <dl className={styles.person}>
      <div>
        <dt>{t('deliverOrder.name')}</dt>
        <dd>{person.fullName}</dd>
      </div>
      <div>
        <dt>{t('deliverOrder.nationalId')}</dt>
        <dd>{person.nationalId}</dd>
      </div>
    </dl>
  );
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
  const { messenger } = order;
  const deliver = useDeliverOrder(order.reservationCode);
  const [cylinders, setCylinders] = useState<CylinderInput[]>(() =>
    Array.from({ length: cylindersToDeliver }, () => EMPTY_CYLINDER),
  );
  // Si solo puede traer esos, ya salen marcados.
  const [returned, setReturned] = useState<string[]>(
    heldCylinders.length === cylindersToReturn ? heldCylinders : [],
  );
  const [isChecked, setIsChecked] = useState(false);
  const [isDocumentSeen, setIsDocumentSeen] = useState(false);
  const isDocumentMissing = messenger !== null && !isDocumentSeen;
  const [showErrors, setShowErrors] = useState(false);

  const change = (index: number, value: CylinderInput) =>
    setCylinders((current) => current.map((cylinder, item) => (item === index ? value : cylinder)));
  const isReturnedWrong = returned.length !== cylindersToReturn;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    const hasErrors = cylinders.some((cylinder) => hasCylinderErrors(cylinder, t));
    if (hasErrors || isReturnedWrong || !isChecked || isDocumentMissing) return;
    try {
      onDelivered(
        await deliver.mutateAsync({
          ...credentials,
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
      <section className={styles.card} aria-labelledby="deliver-person">
        <h2 id="deliver-person">{t('deliverOrder.person')}</h2>
        {messenger ? (
          <>
            <h3>{t('deliverOrder.messenger')}</h3>
            <PersonId person={messenger} />
            <h3>{t('deliverOrder.onBehalfOf')}</h3>
            <PersonId person={order.pickupPerson} />
            <p>{t('deliverOrder.messengerHint')}</p>
          </>
        ) : (
          <>
            <PersonId person={order.pickupPerson} />
            <p>{t('deliverOrder.personHint')}</p>
          </>
        )}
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
        <CheckboxField
          label={t(cylinders.length > 0 ? 'deliverOrder.checks' : 'deliverOrder.checksId')}
          checked={isChecked}
          error={showErrors && !isChecked && t('deliverOrder.errors.checks')}
          onChange={(event) => setIsChecked(event.target.checked)}
        />
        {messenger && (
          <CheckboxField
            label={t('deliverOrder.checksDocument')}
            checked={isDocumentSeen}
            error={showErrors && isDocumentMissing && t('deliverOrder.errors.checks')}
            onChange={(event) => setIsDocumentSeen(event.target.checked)}
          />
        )}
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
