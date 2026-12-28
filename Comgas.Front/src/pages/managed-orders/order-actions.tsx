import { Phone } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Button, ButtonLink } from 'components/button';
import { panelStyles } from 'components/panel';
import type { ManagedOrderSummary, OrderTargetStatus } from 'interfaces/managed-orders';
import { phoneHref } from 'libs/format';

import { ConfirmStatusForm, StatusButtons } from './change-status';
import { ContactForm } from './contact-form';
import styles from './managed-orders.module.css';

type OrderActionsProps = {
  order: ManagedOrderSummary;
  /** Se empieza otra acción: el aviso de la anterior ya no hace falta. */
  onStart: () => void;
  onStatusChanged: (status: OrderTargetStatus) => void;
  onConflict: () => void;
  onContactSaved: () => void;
};

/** Lo que se hace con un pedido sin salir de la lista: llamar, apuntar la llamada y avanzarlo. */
export const OrderActions = ({
  order,
  onStart,
  onStatusChanged,
  onConflict,
  onContactSaved,
}: OrderActionsProps) => {
  const { t } = useTranslation();
  const [open, setOpen] = useState<OrderTargetStatus | 'contact' | null>(null);
  const start = (action: OrderTargetStatus | 'contact') => {
    setOpen(action);
    onStart();
  };
  const close = () => setOpen(null);
  /** El nombre del cliente distingue los botones de un pedido de los de otro. */
  const label = (action: string) =>
    t('managedOrders.actionFor', { action, name: order.holderFullName });

  if (open === 'contact') {
    return (
      <ContactForm
        reservationCode={order.reservationCode}
        onCancel={close}
        onSaved={() => {
          close();
          onContactSaved();
        }}
      />
    );
  }
  if (open && order.allowedStatuses.includes(open)) {
    return (
      <ConfirmStatusForm
        order={order}
        target={open}
        onCancel={close}
        onChanged={() => {
          close();
          onStatusChanged(open);
        }}
        onConflict={() => {
          close();
          onConflict();
        }}
      />
    );
  }
  return (
    <div className={`${panelStyles.actions} ${styles.quickActions}`}>
      <StatusButtons order={order} onChoose={start} labelFor={label} />
      <ButtonLink
        to={phoneHref(order.pickupPhone)}
        variant="outline"
        iconStart={<Phone aria-hidden="true" size={18} />}
        aria-label={label(t('managedOrders.contacts.call', { phone: order.pickupPhone }))}
      >
        {order.pickupPhone}
      </ButtonLink>
      <Button
        variant="outline"
        aria-label={label(t('managedOrders.contacts.add'))}
        onClick={() => start('contact')}
      >
        {t('managedOrders.contacts.add')}
      </Button>
    </div>
  );
};
