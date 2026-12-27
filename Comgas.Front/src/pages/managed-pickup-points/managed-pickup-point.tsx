import { useTranslation } from 'react-i18next';
import { useParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { PanelPage, PanelSection } from 'components/panel';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedMunicipalities, useManagedPickupPoints } from 'queries/managed-pickup-points';
import { useManagedProducts } from 'queries/managed-products';

import { PickupPointForm } from './pickup-point-form';

const PointPage = () => {
  const { t } = useTranslation();
  const { pickupPointId } = useParams();
  const isNew = !pickupPointId;
  const points = useManagedPickupPoints();
  const municipalities = useManagedMunicipalities(isNew);
  const products = useManagedProducts();
  const point = points.data?.find(({ id }) => id === pickupPointId);
  const title = isNew ? t('managedPoints.newTitle') : point?.name ?? t('managedPoints.title');
  usePageTitle(title);

  const isError = products.isError || (isNew ? municipalities.isError : points.isError);
  const isLoaded = isNew
    ? municipalities.data && municipalities.isFetchedAfterMount
    : points.data && points.isFetchedAfterMount;
  // Los datos guardados de antes pueden ser viejos: se espera a los de ahora.
  const isReady = products.data && isLoaded;

  return (
    <PanelPage
      title={title}
      back={{ to: routes.accountPickupPoints, label: t('managedPoints.back') }}
    >
      {isError && <Alert variant="error">{t('managedPoints.error')}</Alert>}
      {!isError && !isReady && <PageLoader label={t('managedPoints.loading')} />}
      {!isError && isReady && !isNew && !point && (
        <Alert variant="error">{t('managedPoints.notFound')}</Alert>
      )}
      {!isError && isReady && (isNew || point) && (
        <PanelSection title={t('managedPoints.data')}>
          <PickupPointForm
            key={point?.id}
            point={point}
            municipalities={municipalities.data?.filter(({ isActive }) => isActive) ?? []}
            products={products.data ?? []}
          />
        </PanelSection>
      )}
    </PanelPage>
  );
};

/** /account/pickup-points/new y /account/pickup-points/{id} (solo administradores). */
export const ManagedPickupPoint = () => (
  <StaffOnly roles={['Administrator']}>
    <PointPage />
  </StaffOnly>
);
