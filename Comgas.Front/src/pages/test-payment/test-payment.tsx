import { useTranslation } from 'react-i18next';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatMoney } from 'libs/format';
import { useCompleteFakePayment } from 'queries/payments';

import styles from './test-payment.module.css';

/**
 * La página de la pasarela simulada: aprobar o rechazar el pago, sin cobrar nada, y volver
 * al pedido con el resultado. Donde no se usa, la API no crea pagos y responde 404.
 */
export const TestPayment = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('testPayment.title'));
  const navigate = useNavigate();
  const { paymentId = '' } = useParams();
  const [searchParams] = useSearchParams();
  const order = searchParams.get('order') ?? '';
  const total = formatMoney(
    {
      amount: Number(searchParams.get('amount')) || 0,
      currency: searchParams.get('currency') ?? 'USD',
    },
    i18n.language,
  );
  const complete = useCompleteFakePayment(paymentId);

  const finish = (succeeded: boolean) =>
    complete.mutate(succeeded, {
      // En lugar de esta página: «Atrás» no debe volver a un pago terminado.
      onSuccess: () =>
        navigate(routes.paidOrder(order, succeeded ? 'ok' : 'failed'), { replace: true }),
    });

  return (
    <div className={styles.page}>
      <h1>{t('testPayment.title')}</h1>
      <Alert variant="info">{t('testPayment.notice')}</Alert>
      <dl className={styles.data}>
        <div>
          <dt>{t('testPayment.order')}</dt>
          <dd>{order}</dd>
        </div>
        <div>
          <dt>{t('testPayment.total')}</dt>
          <dd>{total}</dd>
        </div>
      </dl>
      {complete.isError && (
        <Alert variant="error" title={t('testPayment.errorTitle')}>
          <Link to={routes.myOrder(order)}>{t('testPayment.backToOrder')}</Link>
        </Alert>
      )}
      <Button size="lg" fullWidth disabled={complete.isPending} onClick={() => finish(true)}>
        {t('testPayment.approve')}
      </Button>
      <Button
        size="lg"
        fullWidth
        variant="outline"
        disabled={complete.isPending}
        onClick={() => finish(false)}
      >
        {t('testPayment.reject')}
      </Button>
    </div>
  );
};
