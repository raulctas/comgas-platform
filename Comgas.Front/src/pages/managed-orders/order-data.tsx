import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { panelStyles } from 'components/panel';
import { routes } from 'constants/routes';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { formatDateTime, phoneHref } from 'libs/format';
import { isPreparing } from 'libs/order-status';

import styles from './managed-orders.module.css';

const Row = ({ label, value, href }: { label: string; value: string | null; href?: string }) =>
  value ? (
    <div>
      <dt>{label}</dt>
      <dd>{href ? <a href={href}>{value}</a> : value}</dd>
    </div>
  ) : null;

/**
 * De quién es el pedido, dónde y quién lo recoge y quién lo paga, en una sola caja. Las fechas de
 * cada estado ya están en el historial.
 */
export const OrderData = ({ order }: { order: ManagedOrder }) => {
  const { t, i18n } = useTranslation();
  const { holder, payer, pickupPerson, messenger, pickupPoint } = order;

  return (
    <div className={styles.data}>
      <div>
        <h3>{t('managedOrders.detail.holder')}</h3>
        <dl className={panelStyles.data}>
          <Row label={t('managedOrders.detail.name')} value={holder.fullName} />
          <Row
            label={t('managedOrders.detail.phone')}
            value={holder.phone}
            href={phoneHref(holder.phone ?? '')}
          />
          <div>
            <dt>{t('managedOrders.detail.contract')}</dt>
            <dd>
              <Link to={routes.accountCustomerContract(order.contractNumber)}>
                {order.contractNumber}
              </Link>
            </dd>
          </div>
          <Row
            label={t('managedOrders.detail.emailShort')}
            value={holder.email}
            href={`mailto:${holder.email}`}
          />
        </dl>
      </div>
      <div className={styles.dataPickup}>
        <h3>{t('managedOrders.detail.pickup')}</h3>
        <dl className={panelStyles.data}>
          {messenger && (
            <>
              <Row label={t('managedOrders.detail.messenger')} value={messenger.fullName} />
              <Row
                label={t('managedOrders.detail.messengerPhone')}
                value={messenger.phone}
                href={phoneHref(messenger.phone)}
              />
              <Row label={t('managedOrders.detail.messengerId')} value={messenger.nationalId} />
            </>
          )}
          <Row
            label={t(
              messenger ? 'managedOrders.detail.onBehalfOf' : 'managedOrders.detail.collectedBy',
            )}
            value={pickupPerson.fullName}
          />
          <Row
            label={t('managedOrders.detail.phone')}
            value={pickupPerson.phone}
            href={phoneHref(pickupPerson.phone)}
          />
          <Row label={t('managedOrders.detail.idShort')} value={pickupPerson.nationalId} />
          {pickupPoint && (
            <>
              <Row label={t('managedOrders.detail.point')} value={pickupPoint.name} />
              <Row
                label={t('managedOrders.detail.address')}
                value={`${pickupPoint.address}, ${pickupPoint.municipalityName}`}
              />
            </>
          )}
          <Row
            label={t(`managedOrders.detail.${isPreparing(order.status) ? 'readyBy' : 'from'}`)}
            value={
              order.pickupAvailableFrom && formatDateTime(order.pickupAvailableFrom, i18n.language)
            }
          />
        </dl>
      </div>
      <div>
        <h3>{t('managedOrders.detail.payer')}</h3>
        <dl className={panelStyles.data}>
          <Row label={t('managedOrders.detail.name')} value={payer.fullName} />
          <Row
            label={t('managedOrders.detail.phone')}
            value={payer.phone}
            href={phoneHref(payer.phone ?? '')}
          />
          <Row
            label={t('managedOrders.detail.emailShort')}
            value={payer.email}
            href={`mailto:${payer.email}`}
          />
          <Row
            label={t('managedOrders.detail.country')}
            value={
              new Intl.DisplayNames([i18n.language], { type: 'region' }).of(payer.countryId) ??
              payer.countryId
            }
          />
        </dl>
      </div>
    </div>
  );
};
