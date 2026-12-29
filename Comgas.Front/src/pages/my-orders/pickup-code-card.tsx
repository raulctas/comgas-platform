import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { PanelSection } from 'components/panel';
import { CustomerOrder, usePickupCode } from 'queries/customer-orders';

import styles from './my-order.module.css';
import { SendPickupCode } from './send-pickup-code';

/** El QR que hay que enseñar en el punto y el código por si no se lee. */
export const PickupCodeCard = ({ order }: { order: CustomerOrder }) => {
  const { t } = useTranslation();
  const { reservationCode } = order;
  const code = usePickupCode(reservationCode);

  return (
    <PanelSection title={t('myOrders.pickupCode.title')} className={styles.pickupCode}>
      {code.isPending && <PageLoader label={t('myOrders.pickupCode.loading')} />}
      {code.isError && <Alert variant="error">{t('myOrders.pickupCode.error')}</Alert>}
      {code.data && (
        <div className={styles.code}>
          <img
            src={code.data.qrImage}
            alt={t('myOrders.pickupCode.alt', { code: reservationCode })}
            width={220}
            height={220}
          />
          <div className={styles.codeText}>
            <p>
              {t('myOrders.pickupCode.verification')} <strong>{code.data.verificationCode}</strong>
            </p>
            <p>{t('myOrders.pickupCode.warning')}</p>
            <SendPickupCode order={order} code={code.data} />
          </div>
        </div>
      )}
    </PanelSection>
  );
};
