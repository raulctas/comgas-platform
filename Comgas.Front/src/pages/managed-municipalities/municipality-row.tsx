import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import type { ManagedMunicipality } from 'interfaces/managed-pickup-points';
import { useUpdateCoverage } from 'queries/managed-pickup-points';

import styles from '../managed-orders/managed-orders.module.css';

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
  const servedStyle = openPoints > 0 ? styles.ready : styles.pending;

  return (
    <li className={`${styles.row} ${styles.product}`}>
      <div className={styles.person}>
        <div className={styles.rowMain}>
          <h2 className={styles.holder}>{name}</h2>
          <span>{provinceName}</span>
          <span className={styles.muted}>
            {t('managedMunicipalities.openPoints', { count: openPoints })} ·{' '}
            {t('managedMunicipalities.contracts', { count: contracts })}
          </span>
        </div>
        <span className={`${styles.status} ${isActive ? servedStyle : styles.closed}`}>
          {t(`managedMunicipalities.${isActive ? servedStatus : 'notServed'}`)}
        </span>
      </div>

      {update.isError && <Alert variant="error">{t('managedMunicipalities.saveError')}</Alert>}

      {isConfirming ? (
        <div className={styles.changeForm}>
          <p>{t('managedMunicipalities.confirmRemove', { name })}</p>
          <div className={styles.actions}>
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
        <div className={styles.actions}>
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
              variant="ghost"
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
    </li>
  );
};
