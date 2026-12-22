import { useTranslation } from 'react-i18next';
import { useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { usePageTitle } from 'hooks/use-page-title';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedPickupPoints, useServedMunicipalities } from 'queries/managed-pickup-points';
import { useManagedProducts } from 'queries/managed-products';

import { PickupPointForm } from './pickup-point-form';

import styles from '../managed-orders/managed-orders.module.css';

const PointPage = () => {
  const { t } = useTranslation();
  const { pickupPointId } = useParams();
  const isNew = !pickupPointId;
  const points = useManagedPickupPoints();
  const municipalities = useServedMunicipalities(isNew);
  const products = useManagedProducts();
  const point = points.data?.find(({ id }) => id === pickupPointId);
  const title = isNew ? t('managedPoints.newTitle') : point?.name ?? t('managedPoints.title');
  usePageTitle(title);

  const isError = products.isError || (isNew ? municipalities.isError : points.isError);
  // Los datos guardados de antes pueden ser viejos: se espera a los de ahora.
  const isReady =
    products.data && (isNew ? municipalities.data : points.data && points.isFetchedAfterMount);

  return (
    <div className={styles.page}>
      <h1>{title}</h1>
      {isError && <Alert variant="error">{t('managedPoints.error')}</Alert>}
      {!isError && !isReady && <PageLoader label={t('managedPoints.loading')} />}
      {!isError && isReady && !isNew && !point && (
        <Alert variant="error">{t('managedPoints.notFound')}</Alert>
      )}
      {!isError && isReady && (isNew || point) && (
        <PickupPointForm
          key={point?.id}
          point={point}
          municipalities={municipalities.data ?? []}
          products={products.data ?? []}
        />
      )}
    </div>
  );
};

/** /account/pickup-points/new y /account/pickup-points/{id} (solo administradores). */
export const ManagedPickupPoint = () => (
  <StaffOnly administratorOnly>
    <PointPage />
  </StaffOnly>
);
