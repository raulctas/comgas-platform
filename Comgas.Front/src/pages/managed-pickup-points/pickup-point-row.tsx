import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { Badge, PanelItem, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import type { ManagedPickupPoint } from 'interfaces/managed-pickup-points';
import { ApiError } from 'libs/api/api-error';
import { capitalize, formatOpeningHours, phoneHref } from 'libs/format';
import { useUpdatePickupPoint } from 'queries/managed-pickup-points';

/** Un punto con sus datos; desde aquí se ven sus pedidos y, salvo un gestor, se edita, se cierra y se vuelve a abrir. */
export const PickupPointRow = ({
  point,
  isReadOnly,
}: {
  point: ManagedPickupPoint;
  isReadOnly: boolean;
}) => {
  const { t, i18n } = useTranslation();
  const [isConfirming, setIsConfirming] = useState(false);
  const update = useUpdatePickupPoint(point.id);
  const action = point.isActive ? 'close' : 'open';

  const toggle = async () => {
    try {
      await update.mutateAsync({ ...point, isActive: !point.isActive });
    } catch {
      // El error se muestra debajo.
    }
    setIsConfirming(false);
  };

  return (
    <PanelItem
      title={point.name}
      details={
        <>
          <span>
            {point.municipalityName}, {point.provinceName}
          </span>
          <span>{point.address}</span>
          {point.directions && <span>{point.directions}</span>}
          {point.phone && (
            <span className={panelStyles.links}>
              <a href={phoneHref(point.phone)}>{point.phone}</a>
            </span>
          )}
          <span className={panelStyles.meta}>
            {formatOpeningHours(point.openingHours, i18n.language)
              .map((line) =>
                t('pickupPoints.hoursLine', {
                  days: capitalize(line.days, i18n.language),
                  opensAt: line.opensAt,
                  closesAt: line.closesAt,
                }),
              )
              .join(' · ')}
          </span>
          {point.openOrders > 0 && (
            <span className={panelStyles.meta}>
              {t('managedPoints.openOrders', { count: point.openOrders })}
            </span>
          )}
        </>
      }
      aside={
        <>
          <Badge tone={point.isActive ? 'success' : 'neutral'}>
            {t(`managedPoints.${point.isActive ? 'isOpen' : 'isClosed'}`)}
          </Badge>
          {point.isActive && !point.isMunicipalityActive && (
            <Badge tone="warning">{t('managedPoints.noService')}</Badge>
          )}
          {point.isProvisional && <Badge tone="warning">{t('pickupPoints.provisional')}</Badge>}
        </>
      }
    >
      {update.isError && (
        <Alert variant="error">
          {t(
            `managedPoints.${ApiError.from(update.error).status === 409 ? 'conflict' : 'saveError'}`,
          )}
        </Alert>
      )}

      {isConfirming ? (
        <div className={panelStyles.form}>
          <p>
            {t(`managedPoints.confirm.${action}`, { name: point.name })}
            {point.isActive &&
              point.openOrders > 0 &&
              ` ${t('managedPoints.confirm.pending', { count: point.openOrders })}`}
          </p>
          <div className={panelStyles.actions}>
            <Button isLoading={update.isPending} onClick={() => void toggle()}>
              {t('managedPoints.confirm.submit')}
            </Button>
            <Button
              variant="ghost"
              disabled={update.isPending}
              onClick={() => setIsConfirming(false)}
            >
              {t('managedPoints.cancel')}
            </Button>
          </div>
        </div>
      ) : (
        <div className={panelStyles.actions}>
          {!isReadOnly && (
            <ButtonLink
              variant="outline"
              to={routes.accountPickupPoint(point.id)}
              aria-label={t('managedPoints.editOf', { name: point.name })}
            >
              {t('managedPoints.edit')}
            </ButtonLink>
          )}
          <ButtonLink
            variant={isReadOnly ? 'outline' : 'ghost'}
            to={`${routes.accountOrders}?point=${point.id}`}
            aria-label={t('managedPoints.ordersOf', { name: point.name })}
          >
            {t('managedPoints.orders')}
          </ButtonLink>
          {!isReadOnly && (
            <Button
              variant="ghost"
              aria-label={t(`managedPoints.${action}Of`, { name: point.name })}
              onClick={() => {
                update.reset();
                setIsConfirming(true);
              }}
            >
              {t(`managedPoints.${action}`)}
            </Button>
          )}
        </div>
      )}
    </PanelItem>
  );
};
