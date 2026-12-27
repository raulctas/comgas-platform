import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ManagedOrder, PickupVerification } from 'interfaces/managed-orders';
import { ApiError } from 'libs/api/api-error';
import { StaffOnly } from 'pages/managed-orders';
import { type PickupCredentials, useVerifyPickupCode } from 'queries/managed-orders';

import styles from './deliver-order.module.css';
import { DeliveryForm } from './delivery-form';
import { QrScanner } from './qr-scanner';

const VERIFY_ERRORS = [
  'PickupCodeMismatch',
  'OrderAtAnotherPickupPoint',
  'OrderAlreadyDelivered',
  'PickupNotYetAvailable',
  'TooManyRequests',
];

type FindOrderProps = {
  initialCode: string;
  onVerified: (verification: PickupVerification, credentials: PickupCredentials) => void;
};

/** Primer paso: el QR o, si no se puede leer, el código del pedido y el corto. */
const FindOrder = ({ initialCode, onVerified }: FindOrderProps) => {
  const { t } = useTranslation();
  const verify = useVerifyPickupCode();
  const [reservationCode, setReservationCode] = useState(initialCode);
  const [verificationCode, setVerificationCode] = useState('');

  const check = (credentials: PickupCredentials, code?: string) =>
    verify.mutate(
      { ...credentials, reservationCode: code },
      { onSuccess: (verification) => onVerified(verification, credentials) },
    );
  const submit = (event: FormEvent) => {
    event.preventDefault();
    check({ verificationCode: verificationCode.trim() }, reservationCode.trim().toUpperCase());
  };
  const code = verify.error ? ApiError.from(verify.error).code : undefined;

  return (
    <>
      {verify.isError && (
        <Alert variant="error">
          {t(`deliverOrder.errors.${VERIFY_ERRORS.includes(code ?? '') ? code : 'verify'}`)}
        </Alert>
      )}
      <section className={styles.card} aria-labelledby="deliver-scan">
        <h2 id="deliver-scan">{t('deliverOrder.scanTitle')}</h2>
        <p>{t('deliverOrder.scanHint')}</p>
        <QrScanner onRead={(content) => check({ pickupCode: content })} />
      </section>
      <section className={styles.card} aria-labelledby="deliver-type">
        <h2 id="deliver-type">{t('deliverOrder.typeTitle')}</h2>
        <form className={styles.codes} onSubmit={submit}>
          <TextField
            label={t('deliverOrder.reservationCode')}
            required
            maxLength={20}
            autoCapitalize="characters"
            autoComplete="off"
            value={reservationCode}
            onChange={(event) => setReservationCode(event.target.value)}
          />
          <TextField
            label={t('deliverOrder.verificationCode')}
            hint={t('deliverOrder.verificationCodeHint')}
            required
            maxLength={20}
            autoCapitalize="characters"
            autoComplete="off"
            value={verificationCode}
            onChange={(event) => setVerificationCode(event.target.value)}
          />
          <Button type="submit" variant="secondary" isLoading={verify.isPending}>
            {t('deliverOrder.check')}
          </Button>
        </form>
      </section>
    </>
  );
};

type Step =
  | { name: 'find'; isOutdated?: boolean }
  | { name: 'deliver'; verification: PickupVerification; credentials: PickupCredentials }
  | { name: 'done'; order: ManagedOrder };

const Delivery = () => {
  const { t } = useTranslation();
  usePageTitle(t('deliverOrder.title'));
  const [params] = useSearchParams();
  const [step, setStep] = useState<Step>({ name: 'find' });
  const order = step.name === 'deliver' ? step.verification.order : null;

  return (
    <div className={styles.page}>
      <header>
        <h1>
          {order
            ? t('deliverOrder.orderTitle', { code: order.reservationCode })
            : t('deliverOrder.title')}
        </h1>
        {step.name === 'find' && <p className={styles.lead}>{t('deliverOrder.lead')}</p>}
      </header>

      {step.name === 'find' && (
        <>
          {step.isOutdated && <Alert variant="error">{t('deliverOrder.errors.outdated')}</Alert>}
          <FindOrder
            initialCode={params.get('order') ?? ''}
            onVerified={(verification, credentials) =>
              setStep({ name: 'deliver', verification, credentials })
            }
          />
        </>
      )}

      {step.name === 'deliver' && order && order.status !== 'ReadyForPickup' && (
        <>
          <Alert variant="error">
            {t('deliverOrder.notReady', { status: t(`orderStatus.${order.status}`) })}
          </Alert>
          <div className={styles.actions}>
            <ButtonLink to={routes.accountOrder(order.reservationCode)}>
              {t('deliverOrder.viewOrder')}
            </ButtonLink>
            <Button variant="ghost" onClick={() => setStep({ name: 'find' })}>
              {t('deliverOrder.another')}
            </Button>
          </div>
        </>
      )}

      {step.name === 'deliver' && order?.status === 'ReadyForPickup' && (
        <DeliveryForm
          verification={step.verification}
          credentials={step.credentials}
          onDelivered={(delivered) => setStep({ name: 'done', order: delivered })}
          onOutdated={() => setStep({ name: 'find', isOutdated: true })}
          onCancel={() => setStep({ name: 'find' })}
        />
      )}

      {step.name === 'done' && (
        <>
          <Alert variant="success">
            {t('deliverOrder.done', { code: step.order.reservationCode })}
          </Alert>
          <div className={styles.actions}>
            <Button onClick={() => setStep({ name: 'find' })}>{t('deliverOrder.another')}</Button>
            <Link to={routes.accountOrder(step.order.reservationCode)} className={styles.link}>
              {t('deliverOrder.viewOrder')}
            </Link>
          </div>
        </>
      )}
    </div>
  );
};

/** /account/deliver: entregar un pedido en el punto con su código de recogida (gestores). */
export const DeliverOrder = () => (
  <StaffOnly>
    <Delivery />
  </StaffOnly>
);
