import type { OrderStatus } from 'interfaces/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import { useCustomerOrders } from 'queries/customer-orders';

/** Sin pagar o cancelado no fue una compra. */
const NOT_BOUGHT: OrderStatus[] = ['Placed', 'Cancelled', 'Refunded'];

/** La última compra del cliente, si ha entrado y ya compró. Sin sesión no se piden pedidos. */
export const useLastPurchase = () => {
  const isCustomer = useCurrentUser().data?.role === 'Customer';
  const orders = useCustomerOrders(0, isCustomer);
  return isCustomer
    ? orders.data?.items.find(({ status }) => !NOT_BOUGHT.includes(status))
    : undefined;
};
