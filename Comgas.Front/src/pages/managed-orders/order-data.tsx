import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import type { ManagedOrder } from 'interfaces/managed-orders';
import { formatDateTime } from 'libs/format';

import styles from './managed-orders.module.css';

const Row = ({ label, value, href }: { label: string; value: string | null; href?: string }) =>
  value ? (
    <div>
      <dt>{label}</dt>
      <dd>{href ? <a href={href}>{value}</a> : value}</dd>
    </div>
  ) : null;

const phoneLink = (phone: string | null) => `tel:${(phone ?? '').replace(/[^\d+]/g, '')}`;

/**
 * De quién es el pedido, dónde y quién lo recoge y quién lo paga, en una sola caja. Las fechas de
 * cada estado ya están en el historial. Si recoge el titular, no se repiten sus datos.
 */
export const OrderData = ({ order }: { order: ManagedOrder }) => {
  const { t, i18n } = useTranslation();
  const { holder, payer, pickupPerson, pickupPoint } = order;

  return (
    <div className={styles.data}>
      <div className={styles.dataMain}>
        <h3>{t('managedOrders.detail.holder')}</h3>
        <dl className={styles.compact}>
          <Row label={t('managedOrders.detail.name')} value={holder.fullName} />
          <Row
            label={t('managedOrders.detail.phone')}
            value={holder.phone}
            href={phoneLink(holder.phone)}
          />
          <Row label={t('managedOrders.detail.idShort')} value={holder.nationalId} />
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
          <Row
            label={t('managedOrders.detail.address')}
            value={`${holder.address}, ${order.municipalityName} (${order.provinceName})`}
          />
        </dl>
      </div>
      <div>
        <h3>{t('managedOrders.detail.pickup')}</h3>
        <dl className={styles.compact}>
          <Row
            label={t('managedOrders.detail.collectedBy')}
            value={
              pickupPerson.isHolder
                ? t('managedOrders.detail.collectedByHolder')
                : pickupPerson.fullName
            }
          />
          {!pickupPerson.isHolder && (
            <Row label={t('managedOrders.detail.idShort')} value={pickupPerson.nationalId} />
          )}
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
            label={t('managedOrders.detail.from')}
            value={
              order.pickupAvailableFrom && formatDateTime(order.pickupAvailableFrom, i18n.language)
            }
          />
        </dl>
      </div>
      <div>
        <h3>{t('managedOrders.detail.payer')}</h3>
        <dl className={styles.compact}>
          <Row label={t('managedOrders.detail.name')} value={payer.fullName} />
          <Row
            label={t('managedOrders.detail.phone')}
            value={payer.phone}
            href={phoneLink(payer.phone)}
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
