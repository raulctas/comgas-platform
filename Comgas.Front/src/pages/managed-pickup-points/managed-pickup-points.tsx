import { MapPin, Plus } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useLocation, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { PanelCount, PanelEmpty, PanelFilters, PanelPage, panelStyles } from 'components/panel';
import { SelectField } from 'components/select-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ManagedPickupPoint } from 'interfaces/managed-pickup-points';
import { StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import { useManagedPickupPoints } from 'queries/managed-pickup-points';

import { PickupPointRow } from './pickup-point-row';

const FILTERS: Record<string, (point: ManagedPickupPoint) => boolean> = {
  open: (point) => point.isActive,
  closed: (point) => !point.isActive,
  provisional: (point) => point.isProvisional,
};

const PointsList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const points = useManagedPickupPoints();
  const status = Object.keys(FILTERS).find((key) => key === params.get('status')) ?? '';
  const found = status ? points.data?.filter(FILTERS[status]) : points.data;
  /** Nombre del punto que se acaba de guardar en su ficha. */
  const saved = (useLocation().state as { saved?: string } | null)?.saved;
  /** Un gestor ve los suyos; no los cambia. */
  const isReadOnly = useCurrentUser().data?.role === 'Manager';
  const title = t(isReadOnly ? 'managedPoints.ownTitle' : 'managedPoints.title');
  usePageTitle(title);

  return (
    <PanelPage
      title={title}
      lead={t(isReadOnly ? 'managedPoints.ownLead' : 'managedPoints.lead')}
      action={
        !isReadOnly && (
          <ButtonLink to={routes.accountPickupPointNew} iconStart={<Plus aria-hidden="true" />}>
            {t('managedPoints.add')}
          </ButtonLink>
        )
      }
    >
      {saved && <Alert variant="success">{t('managedPoints.saved', { name: saved })}</Alert>}
      {points.isPending && <PageLoader label={t('managedPoints.loading')} />}
      {points.isError && <Alert variant="error">{t('managedPoints.error')}</Alert>}
      {isReadOnly && points.data?.length === 0 && (
        <PanelEmpty icon={<MapPin />} title={t('managedPoints.ownEmpty')} />
      )}
      {points.data && found && !(isReadOnly && points.data.length === 0) && (
        <>
          {/* Con un solo punto no hay nada que filtrar. */}
          {(!isReadOnly || points.data.length > 1) && (
            <PanelFilters>
              <SelectField
                label={t('managedOrders.filters.status')}
                placeholder={`${t('managedOrders.filters.all')} (${points.data.length})`}
                value={status}
                options={Object.entries(FILTERS).map(([value, matches]) => ({
                  value,
                  label: `${t(`managedPoints.filters.${value}`)} (${points.data.filter(matches).length})`,
                }))}
                onChange={({ target }) => setParams(target.value ? { status: target.value } : {})}
              />
            </PanelFilters>
          )}
          {found.length === 0 ? (
            <PanelEmpty
              icon={<MapPin />}
              title={t('managedOrders.filters.none')}
              onClear={status ? () => setParams({}) : undefined}
            />
          ) : (
            <PanelCount>{t('managedPoints.count', { count: found.length })}</PanelCount>
          )}
          <ul className={panelStyles.list}>
            {found.map((point) => (
              <PickupPointRow key={point.id} point={point} isReadOnly={isReadOnly} />
            ))}
          </ul>
        </>
      )}
    </PanelPage>
  );
};

/** /account/pickup-points: los puntos de entrega; un gestor ve los suyos, sin cambiarlos. */
export const ManagedPickupPoints = () => (
  <StaffOnly>
    <PointsList />
  </StaffOnly>
);
