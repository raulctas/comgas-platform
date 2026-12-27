import { FormEvent, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { panelStyles } from 'components/panel';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import {
  CONTACT_CHANNELS,
  CONTACT_RESULTS,
  type ContactChannel,
  type ContactResult,
} from 'interfaces/managed-orders';
import { useRegisterContact } from 'queries/managed-orders';

/** El límite de la API. */
const NOTE_MAX_LENGTH = 500;

type ContactFormProps = {
  reservationCode: string;
  onSaved: () => void;
  onCancel: () => void;
};

/** Apunta un intento de hablar con el titular: cómo, qué ha pasado y, si hace falta, una nota. */
export const ContactForm = ({ reservationCode, onSaved, onCancel }: ContactFormProps) => {
  const { t } = useTranslation();
  const [channel, setChannel] = useState<ContactChannel>('Phone');
  const [result, setResult] = useState<ContactResult | ''>('');
  const [note, setNote] = useState('');
  const register = useRegisterContact(reservationCode);
  const resultRef = useRef<HTMLSelectElement>(null);
  // Se acaba de abrir para apuntar qué ha pasado: se empieza por ahí.
  useEffect(() => resultRef.current?.focus(), []);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (!result) return;
    register.mutate({ channel, result, note: note.trim() || null }, { onSuccess: onSaved });
  };

  return (
    <form className={panelStyles.form} onSubmit={submit}>
      <SelectField
        ref={resultRef}
        label={t('managedOrders.contacts.result')}
        placeholder={t('managedOrders.contacts.choose')}
        value={result}
        options={CONTACT_RESULTS.map((value) => ({
          value,
          label: t(`managedOrders.contacts.results.${value}`),
        }))}
        onChange={(event) => setResult(event.target.value as ContactResult | '')}
      />
      <SelectField
        label={t('managedOrders.contacts.channel')}
        value={channel}
        options={CONTACT_CHANNELS.map((value) => ({
          value,
          label: t(`managedOrders.contacts.channels.${value}`),
        }))}
        onChange={(event) => setChannel(event.target.value as ContactChannel)}
      />
      <TextField
        label={t('managedOrders.contacts.note')}
        maxLength={NOTE_MAX_LENGTH}
        value={note}
        onChange={(event) => setNote(event.target.value)}
      />
      {register.isError && <Alert variant="error">{t('managedOrders.contacts.error')}</Alert>}
      <div className={panelStyles.actions}>
        <Button type="submit" isLoading={register.isPending} disabled={!result}>
          {t('managedOrders.contacts.save')}
        </Button>
        <Button variant="ghost" disabled={register.isPending} onClick={onCancel}>
          {t('managedOrders.changeStatus.cancel')}
        </Button>
      </div>
    </form>
  );
};
