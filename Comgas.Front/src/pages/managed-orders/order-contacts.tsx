import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import {
  CONTACT_CHANNELS,
  CONTACT_RESULTS,
  type ContactChannel,
  type ContactResult,
  type ManagedOrder,
  ORDER_STATUSES_BY_TAB,
} from 'interfaces/managed-orders';
import { formatDateTime } from 'libs/format';
import { useRegisterContact } from 'queries/managed-orders';

import styles from './managed-orders.module.css';

/** El límite de la API. */
const NOTE_MAX_LENGTH = 500;

/** Intentos de hablar con el titular, el más reciente primero. En un pedido terminado solo se consultan. */
export const OrderContacts = ({ order }: { order: ManagedOrder }) => {
  const { t, i18n } = useTranslation();
  const [channel, setChannel] = useState<ContactChannel>('Phone');
  const [result, setResult] = useState<ContactResult | ''>('');
  const [note, setNote] = useState('');
  const register = useRegisterContact(order.reservationCode);
  const isOpen = ORDER_STATUSES_BY_TAB.open.includes(order.status);

  if (!isOpen && order.contacts.length === 0) {
    return null;
  }

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (!result) return;
    register.mutate(
      { channel, result, note: note.trim() || null },
      {
        onSuccess: () => {
          setResult('');
          setNote('');
        },
      },
    );
  };

  return (
    <section className={styles.card} aria-labelledby="order-contacts">
      <h2 id="order-contacts">{t('managedOrders.contacts.title')}</h2>
      {order.contacts.length > 0 && (
        <ul className={styles.notes}>
          {[...order.contacts].reverse().map((contact) => (
            <li key={contact.occurredAt}>
              <p>
                <strong>{t(`managedOrders.contacts.results.${contact.result}`)}</strong>
                {contact.note && ` — ${contact.note}`}
              </p>
              <small>
                {t(`managedOrders.contacts.channels.${contact.channel}`)} ·{' '}
                <time dateTime={contact.occurredAt}>
                  {formatDateTime(contact.occurredAt, i18n.language)}
                </time>
                {contact.author && ` ${t('managedOrders.detail.by', { name: contact.author })}`}
              </small>
            </li>
          ))}
        </ul>
      )}
      {isOpen && (
        <form className={styles.changeForm} onSubmit={submit}>
          <SelectField
            label={t('managedOrders.contacts.channel')}
            value={channel}
            options={CONTACT_CHANNELS.map((value) => ({
              value,
              label: t(`managedOrders.contacts.channels.${value}`),
            }))}
            onChange={(event) => setChannel(event.target.value as ContactChannel)}
          />
          <SelectField
            label={t('managedOrders.contacts.result')}
            placeholder={t('managedOrders.contacts.choose')}
            value={result}
            options={CONTACT_RESULTS.map((value) => ({
              value,
              label: t(`managedOrders.contacts.results.${value}`),
            }))}
            onChange={(event) => setResult(event.target.value as ContactResult | '')}
          />
          <TextField
            label={t('managedOrders.contacts.note')}
            maxLength={NOTE_MAX_LENGTH}
            value={note}
            onChange={(event) => setNote(event.target.value)}
          />
          {register.isError && <Alert variant="error">{t('managedOrders.contacts.error')}</Alert>}
          <div className={styles.actions}>
            <Button
              type="submit"
              variant="outline"
              isLoading={register.isPending}
              disabled={!result}
            >
              {t('managedOrders.contacts.save')}
            </Button>
          </div>
        </form>
      )}
    </section>
  );
};
