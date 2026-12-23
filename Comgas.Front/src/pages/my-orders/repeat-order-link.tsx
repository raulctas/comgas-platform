import { RefreshCw } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import type { CustomerOrder } from 'queries/customer-orders';

/** Abre la compra con el contrato, los servicios y el punto de este pedido; uno sin pagar no se repite. */
export const RepeatOrderLink = ({
  order,
}: {
  order: Pick<CustomerOrder, 'reservationCode' | 'status'>;
}) => {
  const { t } = useTranslation();

  return order.status === 'Placed' ? null : (
    <ButtonLink
      to={routes.repeatOrder(order.reservationCode)}
      variant="secondary"
      iconStart={<RefreshCw aria-hidden="true" size={18} />}
    >
      {t('myOrders.repeat')}
      <span className="visually-hidden"> {order.reservationCode}</span>
    </ButtonLink>
  );
};
