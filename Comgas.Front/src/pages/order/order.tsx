import { CircleAlert, CircleCheck, Mail } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useEffect } from 'react';
import { useParams, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { formatMoney } from 'libs/format';
import {
  goToGateway,
  loadOrderAccess,
  saveOrderAccess,
  useDownloadInvoice,
  useOrder,
  usePickupCode,
  useRetryPayment,
} from 'queries/orders';

import styles from './order.module.css';

/**
 * Seguimiento del pedido (/orders/{código}?t={token}, HU-10): estado, QR, punto con
 * horario, desde cuándo recoger y línea de tiempo. Tras la pasarela, además, el
 * resultado del pago con reintento.
 */
export const Order = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('orderPage.title'));
  const { reservationCode = '' } = useParams();
  const [searchParams] = useSearchParams();
  const accessToken = searchParams.get('t') ?? loadOrderAccess(reservationCode) ?? '';
  const failed = searchParams.get('payment') === 'failed';
  const retry = useRetryPayment();
  const order = useOrder(reservationCode, accessToken);
  const invoice = useDownloadInvoice();
  const pickup = usePickupCode(reservationCode, accessToken, Boolean(order.data?.hasPickupCode));

  // El token sale de la barra de direcciones (no queda en el historial ni en capturas); se guarda en este navegador.
  useEffect(() => {
    if (searchParams.get('t')) {
      saveOrderAccess(reservationCode, accessToken);
      window.history.replaceState(null, '', window.location.pathname);
    }
  }, [accessToken, reservationCode, searchParams]);

  const detail = order.data;
  const tracking = detail && (
    <section className={styles.detail} aria-label={t('orderPage.detail.title')}>
      <p>
        <strong>{t('orderPage.detail.status')}:</strong> {t(`orderPage.status.${detail.status}`)}
      </p>
      {pickup.data && (
        <figure className={styles.qr}>
          <div dangerouslySetInnerHTML={{ __html: pickup.data.qrSvg }} />
          <figcaption>
            {t('orderPage.detail.verificationCode')}: <strong>{pickup.data.verificationCode}</strong>
          </figcaption>
        </figure>
      )}
      <p>
        <strong>{detail.pickupPoint.name}</strong> · {detail.pickupPoint.address}
      </p>
      <ul className={styles.hours}>
        {detail.pickupPoint.openingHours.map((day) => (
          <li key={day.weekDay}>
            {t(`weekDays.${day.weekDay}`)}: {day.opensAt}–{day.closesAt}
          </li>
        ))}
      </ul>
      {detail.pickupAvailableFrom && (
        <p>
          {t('orderPage.detail.from', {
            date: new Date(detail.pickupAvailableFrom).toLocaleString(i18n.language),
          })}
        </p>
      )}
      <p>
        {t('orderPage.detail.total')}:{' '}
        {formatMoney({ amount: detail.total.amount, currency: detail.total.currencyId }, i18n.language)}
      </p>
      {detail.status !== 'Placed' && (
        <>
          <Button
            variant="outline"
            isLoading={invoice.isPending}
            onClick={() => invoice.mutate({ reservationCode, accessToken })}
          >
            {t('orderPage.detail.invoice')}
          </Button>
          {invoice.isError && <p role="alert">{t('orderPage.detail.invoiceNotReady')}</p>}
        </>
      )}
      <ol className={styles.timeline}>
        {detail.timeline.map((item) => (
          <li key={`${item.occurredAt}-${item.type}`}>
            {new Date(item.occurredAt).toLocaleString(i18n.language)} ·{' '}
            {item.status ? t(`orderPage.status.${item.status}`) : item.type}
          </li>
        ))}
      </ol>
    </section>
  );

  return (
    <div className={styles.page}>
      {failed ? (
        <>
          <CircleAlert aria-hidden="true" size={56} className={styles.iconError} />
          <h1>{t('orderPage.failed.title')}</h1>
          <p className={styles.lead}>{t('orderPage.failed.text', { code: reservationCode })}</p>
          {retry.error && (
            <Alert variant="error" title={t('orderPage.failed.retryError')}>
              {ApiError.from(retry.error).code === 'OrderInvalidStatusTransition'
                ? t('orderPage.failed.alreadyPaid')
                : t('orderPage.failed.tryLater')}
            </Alert>
          )}
          <Button
            size="lg"
            isLoading={retry.isPending}
            disabled={!accessToken}
            onClick={() =>
              retry.mutate(
                { reservationCode, accessToken },
                { onSuccess: (redirect) => goToGateway(redirect) },
              )
            }
          >
            {t('orderPage.failed.retry')}
          </Button>
        </>
      ) : searchParams.get('payment') === 'ok' ? (
        <>
          <CircleCheck aria-hidden="true" size={56} className={styles.icon} />
          <h1>{t('orderPage.paid.title')}</h1>
          <p className={styles.lead}>{t('orderPage.paid.text', { code: reservationCode })}</p>
          <p className={styles.mail}>
            <Mail aria-hidden="true" size={20} />
            <span>{t('orderPage.paid.mail')}</span>
          </p>
        </>
      ) : (
        <h1>{t('orderPage.title')} {reservationCode}</h1>
      )}
      {tracking}
      {order.isError && (
        <Alert variant="error" title={t('orderPage.notFound.title')}>
          {t('orderPage.notFound.text')}
        </Alert>
      )}
      <ButtonLink to={routes.orderFind} size="lg" variant="outline">
        {t('orderPage.find')}
      </ButtonLink>
      <ButtonLink to={routes.home} size="lg" variant="outline">
        {t('common.homeLink')}
      </ButtonLink>
    </div>
  );
};
