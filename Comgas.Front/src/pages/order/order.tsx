import { CircleAlert, CircleCheck, Mail } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useParams, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { goToGateway, loadOrderAccess, useRetryPayment } from 'queries/orders';

import styles from './order.module.css';

/**
 * Página del pedido (/orders/{código}?t={token}). Por ahora, la vuelta de la pasarela:
 * pago recibido (el QR llega por correo) o pago no completado, con reintento. El
 * seguimiento completo llega con F2-14.
 */
export const Order = () => {
  const { t } = useTranslation();
  usePageTitle(t('orderPage.title'));
  const { reservationCode = '' } = useParams();
  const [searchParams] = useSearchParams();
  const accessToken = searchParams.get('t') ?? loadOrderAccess(reservationCode) ?? '';
  const failed = searchParams.get('payment') === 'failed';
  const retry = useRetryPayment();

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
      ) : (
        <>
          <CircleCheck aria-hidden="true" size={56} className={styles.icon} />
          <h1>{t('orderPage.paid.title')}</h1>
          <p className={styles.lead}>{t('orderPage.paid.text', { code: reservationCode })}</p>
          <p className={styles.mail}>
            <Mail aria-hidden="true" size={20} />
            <span>{t('orderPage.paid.mail')}</span>
          </p>
        </>
      )}
      <ButtonLink to={routes.home} size="lg" variant="outline">
        {t('common.homeLink')}
      </ButtonLink>
    </div>
  );
};
