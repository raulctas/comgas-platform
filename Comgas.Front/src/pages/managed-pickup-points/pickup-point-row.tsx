import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import type { ManagedPickupPoint } from 'interfaces/managed-pickup-points';
import { ApiError } from 'libs/api/api-error';
import { capitalize, formatOpeningHours } from 'libs/format';
import { useUpdatePickupPoint } from 'queries/managed-pickup-points';

import styles from '../managed-orders/managed-orders.module.css';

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
    <li className={`${styles.row} ${styles.product}`}>
      <div className={styles.person}>
        <div className={styles.rowMain}>
          <h2 className={styles.holder}>{point.name}</h2>
          <span>
            {point.municipalityName}, {point.provinceName}
          </span>
          <span>{point.address}</span>
          {point.directions && <span>{point.directions}</span>}
          {point.phone && <span>{point.phone}</span>}
          <span className={styles.muted}>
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
            <span className={styles.muted}>
              {t('managedPoints.openOrders', { count: point.openOrders })}
            </span>
          )}
        </div>
        <div className={styles.badges}>
          <span className={`${styles.status} ${point.isActive ? styles.ready : styles.closed}`}>
            {t(`managedPoints.${point.isActive ? 'isOpen' : 'isClosed'}`)}
          </span>
          {point.isActive && !point.isMunicipalityActive && (
            <span className={`${styles.status} ${styles.pending}`}>
              {t('managedPoints.noService')}
            </span>
          )}
          {point.isProvisional && (
            <span className={`${styles.status} ${styles.pending}`}>
              {t('pickupPoints.provisional')}
            </span>
          )}
        </div>
      </div>

      {update.isError && (
        <Alert variant="error">
          {t(
            `managedPoints.${ApiError.from(update.error).status === 409 ? 'conflict' : 'saveError'}`,
          )}
        </Alert>
      )}

      {isConfirming ? (
        <div className={styles.changeForm}>
          <p>
            {t(`managedPoints.confirm.${action}`, { name: point.name })}
            {point.isActive &&
              point.openOrders > 0 &&
              ` ${t('managedPoints.confirm.pending', { count: point.openOrders })}`}
          </p>
          <div className={styles.actions}>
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
        <div className={styles.actions}>
          <ButtonLink
            variant={isReadOnly ? 'outline' : 'ghost'}
            to={`${routes.accountOrders}?point=${point.id}`}
            aria-label={t('managedPoints.ordersOf', { name: point.name })}
          >
            {t('managedPoints.orders')}
          </ButtonLink>
          {!isReadOnly && (
            <>
              <ButtonLink
                variant="outline"
                to={routes.accountPickupPoint(point.id)}
                aria-label={t('managedPoints.editOf', { name: point.name })}
              >
                {t('managedPoints.edit')}
              </ButtonLink>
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
            </>
          )}
        </div>
      )}
    </li>
  );
};
