import { Plus } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedPickupPoints } from 'queries/managed-pickup-points';

import { PickupPointRow } from './pickup-point-row';

import styles from '../managed-orders/managed-orders.module.css';

const PointsList = () => {
  const { t } = useTranslation();
  const points = useManagedPickupPoints();
  /** Nombre del punto que se acaba de guardar en su ficha. */
  const saved = (useLocation().state as { saved?: string } | null)?.saved;
  usePageTitle(t('managedPoints.title'));

  return (
    <div className={styles.page}>
      <div className={styles.titleRow}>
        <h1>{t('managedPoints.title')}</h1>
        <ButtonLink to={routes.accountPickupPointNew} iconStart={<Plus aria-hidden="true" />}>
          {t('managedPoints.add')}
        </ButtonLink>
      </div>
      <p className={styles.productsLead}>{t('managedPoints.lead')}</p>
      {saved && <Alert variant="success">{t('managedPoints.saved', { name: saved })}</Alert>}
      {points.isPending && <PageLoader label={t('managedPoints.loading')} />}
      {points.isError && <Alert variant="error">{t('managedPoints.error')}</Alert>}
      {points.data && (
        <>
          <p className={styles.count}>{t('managedPoints.count', { count: points.data.length })}</p>
          <ul className={styles.list}>
            {points.data.map((point) => (
              <PickupPointRow key={point.id} point={point} />
            ))}
          </ul>
        </>
      )}
    </div>
  );
};

/** /account/pickup-points: los puntos de entrega (solo administradores). */
export const ManagedPickupPoints = () => (
  <StaffOnly administratorOnly>
    <PointsList />
  </StaffOnly>
);
