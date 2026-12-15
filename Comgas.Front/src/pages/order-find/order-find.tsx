import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import { usePageTitle } from 'hooks/use-page-title';
import { useResendAccessLink } from 'queries/orders';

import styles from '../order/order.module.css';

/** /orders/find: código y correo del pagador → enlace nuevo por correo (siempre la misma respuesta). */
export const OrderFind = () => {
  const { t } = useTranslation();
  usePageTitle(t('orderFindPage.title'));
  const [reservationCode, setReservationCode] = useState('');
  const [email, setEmail] = useState('');
  const resend = useResendAccessLink();

  return (
    <div className={styles.page}>
      <h1>{t('orderFindPage.title')}</h1>
      <p className={styles.lead}>{t('orderFindPage.lead')}</p>
      {resend.isSuccess ? (
        <Alert variant="success" title={t('orderFindPage.sentTitle')}>
          {t('orderFindPage.sent')}
        </Alert>
      ) : (
        <form
          className={styles.detail}
          onSubmit={(event) => {
            event.preventDefault();
            resend.mutate({ reservationCode: reservationCode.trim().toUpperCase(), email: email.trim() });
          }}
        >
          <TextField
            label={t('orderFindPage.code')}
            required
            value={reservationCode}
            onChange={(event) => setReservationCode(event.target.value)}
          />
          <TextField
            label={t('orderFindPage.email')}
            type="email"
            required
            value={email}
            onChange={(event) => setEmail(event.target.value)}
          />
          <Button type="submit" size="lg" isLoading={resend.isPending}>
            {t('orderFindPage.submit')}
          </Button>
        </form>
      )}
    </div>
  );
};
