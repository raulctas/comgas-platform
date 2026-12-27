import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';
import { PanelLog, PanelSection, panelStyles } from 'components/panel';
import { type ManagedOrder, ORDER_STATUSES_BY_TAB } from 'interfaces/managed-orders';

import { ContactForm } from './contact-form';

/** Intentos de hablar con el titular, el más reciente primero. En un pedido terminado, o para la dirección, solo se consultan. */
export const OrderContacts = ({
  order,
  canManage,
}: {
  order: ManagedOrder;
  canManage: boolean;
}) => {
  const { t } = useTranslation();
  const [isAdding, setIsAdding] = useState(false);
  const isOpen = canManage && ORDER_STATUSES_BY_TAB.open.includes(order.status);

  if (!isOpen && order.contacts.length === 0) {
    return null;
  }

  return (
    <PanelSection title={t('managedOrders.contacts.title')}>
      {order.contacts.length > 0 && (
        <PanelLog
          entries={[...order.contacts].reverse().map((contact) => ({
            id: contact.occurredAt,
            at: contact.occurredAt,
            author: contact.author,
            text: (
              <>
                <strong>{t(`managedOrders.contacts.results.${contact.result}`)}</strong>
                {` (${t(`managedOrders.contacts.channels.${contact.channel}`)})`}
                {contact.note && `: ${contact.note}`}
              </>
            ),
          }))}
        />
      )}
      {isOpen &&
        (isAdding ? (
          <ContactForm
            reservationCode={order.reservationCode}
            onSaved={() => setIsAdding(false)}
            onCancel={() => setIsAdding(false)}
          />
        ) : (
          <div className={panelStyles.actions}>
            <Button variant="outline" onClick={() => setIsAdding(true)}>
              {t('managedOrders.contacts.add')}
            </Button>
          </div>
        ))}
    </PanelSection>
  );
};
