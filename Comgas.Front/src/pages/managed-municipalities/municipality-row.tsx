import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { Badge, PanelItem, panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import type { ManagedMunicipality } from 'interfaces/managed-pickup-points';
import { useUpdateCoverage } from 'queries/managed-pickup-points';

/** Un municipio: sus puntos, sus contratos y el botón para darle o quitarle el servicio. */
export const MunicipalityRow = ({
  municipality,
  onAdded,
}: {
  municipality: ManagedMunicipality;
  onAdded: (municipality: ManagedMunicipality) => void;
}) => {
  const { t } = useTranslation();
  const [isConfirming, setIsConfirming] = useState(false);
  const update = useUpdateCoverage();
  const { id, name, provinceName, isActive, openPoints, contracts } = municipality;
  const servedStatus = openPoints > 0 ? 'served' : 'missingPoint';
  const servedTone = openPoints > 0 ? 'success' : 'warning';

  return (
    <PanelItem
      title={name}
      details={
        <>
          <span>{provinceName}</span>
          <span className={panelStyles.meta}>
            {t('managedMunicipalities.openPoints', { count: openPoints })} ·{' '}
            {t('managedMunicipalities.contracts', { count: contracts })}
          </span>
        </>
      }
      aside={
        <Badge tone={isActive ? servedTone : 'neutral'}>
          {t(`managedMunicipalities.${isActive ? servedStatus : 'notServed'}`)}
        </Badge>
      }
    >
      {update.isError && <Alert variant="error">{t('managedMunicipalities.saveError')}</Alert>}

      {isConfirming ? (
        <div className={panelStyles.form}>
          <p>{t('managedMunicipalities.confirmRemove', { name })}</p>
          <div className={panelStyles.actions}>
            <Button
              isLoading={update.isPending}
              onClick={() =>
                update.mutate({ id, isActive: false }, { onSettled: () => setIsConfirming(false) })
              }
            >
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
          {isActive && openPoints === 0 && (
            <ButtonLink
              variant="outline"
              to={`${routes.accountPickupPointNew}?municipality=${id}`}
              aria-label={t('managedMunicipalities.addPointIn', { name })}
            >
              {t('managedPoints.add')}
            </ButtonLink>
          )}
          {isActive ? (
            <Button
              variant={openPoints === 0 ? 'ghost' : 'outline'}
              aria-label={t('managedMunicipalities.removeOf', { name })}
              onClick={() => {
                update.reset();
                setIsConfirming(true);
              }}
            >
              {t('managedMunicipalities.remove')}
            </Button>
          ) : (
            <Button
              variant="outline"
              aria-label={t('managedMunicipalities.addOf', { name })}
              isLoading={update.isPending}
              onClick={() =>
                update.mutate({ id, isActive: true }, { onSuccess: () => onAdded(municipality) })
              }
            >
              {t('managedMunicipalities.add')}
            </Button>
          )}
        </div>
      )}
    </PanelItem>
  );
};
