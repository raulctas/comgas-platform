import { RefreshCw } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import type { OrderStatus } from 'interfaces/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import { useCustomerOrders } from 'queries/customer-orders';

import styles from './home.module.css';

/** Sin pagar o cancelado no fue una compra. */
const NOT_BOUGHT: OrderStatus[] = ['Placed', 'Cancelled', 'Refunded'];

const LastOrder = () => {
  const { t } = useTranslation();
  const orders = useCustomerOrders(0);
  const last = orders.data?.items.find(({ status }) => !NOT_BOUGHT.includes(status));

  return last ? (
    <div className={styles.repeat}>
      <ButtonLink
        to={routes.repeatOrder(last.reservationCode)}
        size="lg"
        iconStart={<RefreshCw aria-hidden="true" size={20} />}
      >
        {t('home.hero.repeatCta')}
      </ButtonLink>
      <p className={styles.heroNote}>
        {t('myOrders.items', { count: last.itemsQuantity })} ·{' '}
        {t('myOrders.collects', { point: last.pickupPointName, name: last.pickupFullName })}
      </p>
    </div>
  ) : null;
};

/** En la portada, para quien ya compró: repetir su última compra con un clic. */
export const RepeatLastOrder = () =>
  useCurrentUser().data?.role === 'Customer' ? <LastOrder /> : null;
