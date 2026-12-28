import { type FormEvent, useId, useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { TextareaField } from 'components/textarea-field';
import { COMPANY } from 'constants/company';
import { routes } from 'constants/routes';
import type { ComplaintType } from 'interfaces/complaints';
import { ApiError } from 'libs/api/api-error';
import { useCurrentUser } from 'queries/accounts';
import { useSubmitComplaint } from 'queries/complaints';
import { useAllPickupPoints } from 'queries/pickup-points';

import styles from './contact.module.css';

/** No es sobre un punto: hay que decirlo, para que nadie se lo deje sin querer. */
const NO_POINT = 'none';

const TYPES: ComplaintType[] = ['Complaint', 'Suggestion'];

const EMPTY = { type: '', point: '', order: '', message: '' };

interface MessageFormProps {
  /** Una consulta no pregunta el tipo ni el punto de entrega. */
  kind: 'contact' | 'complaint';
}

/**
 * Enviar una consulta, o una queja o sugerencia. No hace falta cuenta; con ella, el nombre y el correo ya salen
 * puestos.
 */
export const MessageForm = ({ kind }: MessageFormProps) => {
  const isContact = kind === 'contact';
  const { t, i18n } = useTranslation();
  const titleId = useId();
  const user = useCurrentUser().data;
  const points = useAllPickupPoints().data ?? [];
  const submit = useSubmitComplaint();
  const [form, setForm] = useState(EMPTY);
  /** null: sin tocar, los de la cuenta. */
  const [sender, setSender] = useState<{ name: string | null; email: string | null }>({
    name: null,
    email: null,
  });
  const name = sender.name ?? user?.fullName ?? '';
  const email = sender.email ?? user?.email ?? '';
  const set = (field: keyof typeof EMPTY) => (event: { target: { value: string } }) =>
    setForm((current) => ({ ...current, [field]: event.target.value }));

  const send = (event: FormEvent) => {
    event.preventDefault();
    submit.mutate({
      type: isContact ? 'Contact' : (form.type as ComplaintType),
      pickupPointId: isContact || form.point === NO_POINT ? null : form.point,
      reservationCode: form.order.trim().toUpperCase() || null,
      message: form.message.trim(),
      senderName: name.trim(),
      senderEmail: email.trim(),
      languageCode: i18n.language.startsWith('en') ? 'en' : 'es',
    });
  };

  if (submit.isSuccess) {
    return (
      <Alert
        variant="success"
        title={t('contactPage.complaint.sentTitle')}
        action={
          <Button
            variant="outline"
            onClick={() => {
              setForm(EMPTY);
              submit.reset();
            }}
          >
            {t(`contactPage.${kind}.another`)}
          </Button>
        }
      >
        {t('contactPage.complaint.sent', { code: submit.data, email: email.trim() })}
      </Alert>
    );
  }

  const isTooMany = submit.error ? ApiError.from(submit.error).status === 429 : false;
  return (
    <section aria-labelledby={titleId} className={styles.panel}>
      <h2 id={titleId}>{t(`contactPage.${kind}.formTitle`)}</h2>
      <form className={styles.form} onSubmit={send}>
        {!isContact && (
          <>
            <SelectField
              label={t('contactPage.complaint.type')}
              placeholder={t('contactPage.complaint.choose')}
              required
              options={TYPES.map((value) => ({ value, label: t(`complaints.types.${value}`) }))}
              value={form.type}
              onChange={set('type')}
            />
            <SelectField
              label={t('contactPage.complaint.point')}
              placeholder={t('contactPage.complaint.choose')}
              required
              options={[
                ...points.map(({ id, name: label }) => ({ value: id, label })),
                { value: NO_POINT, label: t('contactPage.complaint.noPoint') },
              ]}
              value={form.point}
              onChange={set('point')}
            />
          </>
        )}
        <TextField
          label={t('contactPage.complaint.order')}
          hint={t('contactPage.complaint.orderHint')}
          // Los del código de un pedido: 10 letras y números, sin O, I, 0 ni 1.
          pattern="\s*[A-HJ-NP-Za-hj-np-z2-9]{10}\s*"
          title={t('contactPage.complaint.orderHint')}
          autoComplete="off"
          value={form.order}
          onChange={set('order')}
        />
        <TextareaField
          label={t(`contactPage.${kind}.message`)}
          rows={6}
          minLength={10}
          maxLength={4000}
          required
          value={form.message}
          onChange={set('message')}
        />
        <TextField
          label={t('contactPage.complaint.name')}
          autoComplete="name"
          minLength={2}
          maxLength={120}
          required
          value={name}
          onChange={({ target }) => setSender((current) => ({ ...current, name: target.value }))}
        />
        <TextField
          label={t('contactPage.complaint.email')}
          hint={t('contactPage.complaint.emailHint')}
          type="email"
          autoComplete="email"
          maxLength={254}
          required
          value={email}
          onChange={({ target }) => setSender((current) => ({ ...current, email: target.value }))}
        />
        <p className={styles.note}>
          <Trans
            i18nKey="contactPage.privacy"
            components={{ privacy: <Link to={routes.privacy} /> }}
          />
        </p>
        {submit.isError && (
          <Alert variant="error" title={t('contactPage.complaint.errorTitle')}>
            {t(
              isTooMany ? 'contactPage.complaint.errorTooMany' : 'contactPage.complaint.errorText',
              { email: COMPANY.contactEmail },
            )}
          </Alert>
        )}
        <div>
          <Button type="submit" size="lg" isLoading={submit.isPending}>
            {t('contactPage.complaint.submit')}
          </Button>
        </div>
      </form>
    </section>
  );
};
