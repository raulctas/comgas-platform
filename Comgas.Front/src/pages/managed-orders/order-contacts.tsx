import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';
import { type ManagedOrder, ORDER_STATUSES_BY_TAB } from 'interfaces/managed-orders';
import { formatDateTime } from 'libs/format';

import { ContactForm } from './contact-form';
import styles from './managed-orders.module.css';

/** Intentos de hablar con el titular, el más reciente primero. En un pedido terminado, o para la dirección, solo se consultan. */
export const OrderContacts = ({
  order,
  canManage,
}: {
  order: ManagedOrder;
  canManage: boolean;
}) => {
  const { t, i18n } = useTranslation();
  const [isAdding, setIsAdding] = useState(false);
  const isOpen = canManage && ORDER_STATUSES_BY_TAB.open.includes(order.status);

  if (!isOpen && order.contacts.length === 0) {
    return null;
  }

  return (
    <section className={styles.card} aria-labelledby="order-contacts">
      <h2 id="order-contacts">{t('managedOrders.contacts.title')}</h2>
      {order.contacts.length > 0 && (
        <ul className={styles.notes}>
          {[...order.contacts].reverse().map((contact) => (
            <li key={contact.occurredAt}>
              <p>
                <strong>{t(`managedOrders.contacts.results.${contact.result}`)}</strong>
                {contact.note && ` — ${contact.note}`}
              </p>
              <small>
                {t(`managedOrders.contacts.channels.${contact.channel}`)} ·{' '}
                <time dateTime={contact.occurredAt}>
                  {formatDateTime(contact.occurredAt, i18n.language)}
                </time>
                {contact.author && ` ${t('managedOrders.detail.by', { name: contact.author })}`}
              </small>
            </li>
          ))}
        </ul>
      )}
      {isOpen &&
        (isAdding ? (
          <ContactForm
            reservationCode={order.reservationCode}
            onSaved={() => setIsAdding(false)}
            onCancel={() => setIsAdding(false)}
          />
        ) : (
          <div className={styles.actions}>
            <Button variant="outline" onClick={() => setIsAdding(true)}>
              {t('managedOrders.contacts.add')}
            </Button>
          </div>
        ))}
    </section>
  );
};
