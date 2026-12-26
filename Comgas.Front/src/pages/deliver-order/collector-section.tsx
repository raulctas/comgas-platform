import { useTranslation } from 'react-i18next';

import { CheckboxField } from 'components/checkbox-field';
import { TextField } from 'components/text-field';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { translateError } from 'libs/validation';

import { type Collector, otherSchema } from './collector';
import styles from './deliver-order.module.css';

interface CollectorSectionProps {
  order: ManagedOrder;
  value: Collector;
  showErrors: boolean;
  onChange: (value: Collector) => void;
}

/**
 * Elegir quién ha venido. Con mensajero solo valen él o el cliente final; sin él puede venir otra
 * persona con el carné del cliente final, y se apunta quién es.
 */
export const CollectorSection = ({ order, value, showErrors, onChange }: CollectorSectionProps) => {
  const { t } = useTranslation();
  const { messenger, pickupPerson } = order;
  const people = messenger ? [messenger, pickupPerson] : [pickupPerson];
  const errors =
    showErrors && value.type === 'other'
      ? otherSchema
          .safeParse(value)
          .error?.issues.reduce<
            Record<string, { message: string }>
          >((all, issue) => ({ [String(issue.path[0])]: issue, ...all }), {})
      : undefined;

  return (
    <fieldset className={styles.collectors}>
      <legend>
        <h2>{t('deliverOrder.person')}</h2>
      </legend>
      {people.map((person) => (
        <label key={person.nationalId} className={styles.collector}>
          <input
            type="radio"
            name="collector"
            checked={value.type === 'known' && value.person.nationalId === person.nationalId}
            onChange={() => onChange({ type: 'known', person })}
          />
          <span>
            <strong>{person.fullName}</strong>
            <span>{t('deliverOrder.idNumber', { id: person.nationalId })}</span>
            {messenger && (
              <span>
                {t(person === messenger ? 'deliverOrder.messenger' : 'deliverOrder.customer')}
              </span>
            )}
          </span>
        </label>
      ))}
      {!messenger && (
        <label className={styles.collector}>
          <input
            type="radio"
            name="collector"
            checked={value.type === 'other'}
            onChange={() =>
              onChange({ type: 'other', fullName: '', nationalId: '', isCustomerIdSeen: false })
            }
          />
          <span>
            <strong>{t('deliverOrder.other')}</strong>
            <span>{t('deliverOrder.otherHint', { name: pickupPerson.fullName })}</span>
          </span>
        </label>
      )}
      {value.type === 'other' && (
        <>
          <TextField
            label={t('deliverOrder.name')}
            autoComplete="off"
            required
            value={value.fullName}
            error={translateError(t, errors?.fullName)}
            onChange={(event) => onChange({ ...value, fullName: event.target.value })}
          />
          <TextField
            label={t('deliverOrder.nationalId')}
            inputMode="numeric"
            maxLength={11}
            autoComplete="off"
            required
            value={value.nationalId}
            error={translateError(t, errors?.nationalId)}
            onChange={(event) => onChange({ ...value, nationalId: event.target.value })}
          />
          <CheckboxField
            label={t('deliverOrder.checksCustomerId', { name: pickupPerson.fullName })}
            checked={value.isCustomerIdSeen}
            error={showErrors && !value.isCustomerIdSeen && t('deliverOrder.errors.checks')}
            onChange={(event) => onChange({ ...value, isCustomerIdSeen: event.target.checked })}
          />
        </>
      )}
      <p>{t('deliverOrder.personHint')}</p>
    </fieldset>
  );
};
