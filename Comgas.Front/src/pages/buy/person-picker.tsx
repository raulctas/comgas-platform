import { IdCard, UserPlus } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import type { Contact } from 'queries/contacts';

import { ContactFields } from '../pickup-contacts/contact-fields';
import type { useContactForm } from '../pickup-contacts/use-contact-form';
import styles from './buy.module.css';

interface PersonPickerProps {
  /** El nombre del grupo de opciones. */
  name: string;
  title: string;
  /** Qué se dice si no hay nadie en la lista. */
  emptyText: string;
  contacts: Contact[];
  contactId?: string;
  /** Se están escribiendo los datos de alguien nuevo. */
  isAdding: boolean;
  newContact: ReturnType<typeof useContactForm>;
  onChoose: (contactId: string) => void;
  onAdd: () => void;
}

/** Elegir a alguien de la lista del cliente o escribir los datos de otra persona. */
export const PersonPicker = ({
  name,
  title,
  emptyText,
  contacts,
  contactId,
  isAdding,
  newContact,
  onChoose,
  onAdd,
}: PersonPickerProps) => {
  const { t } = useTranslation();

  return (
    <fieldset className={styles.points}>
      <legend className={styles.legend}>{title}</legend>
      {contacts.length === 0 && <p className={styles.muted}>{emptyText}</p>}
      {contacts.map((contact) => (
        <label key={contact.contactId} className={styles.point}>
          <input
            type="radio"
            name={name}
            value={contact.contactId}
            checked={!isAdding && contact.contactId === contactId}
            onChange={() => onChoose(contact.contactId)}
          />
          <span className={styles.pointBody}>
            <span className={styles.pointName}>{contact.fullName}</span>
            <span className={styles.pointLine}>
              <IdCard aria-hidden="true" size={16} />
              {contact.nationalId}
            </span>
          </span>
        </label>
      ))}
      {contacts.length > 0 && (
        <label className={styles.point}>
          <input type="radio" name={name} value="new" checked={isAdding} onChange={onAdd} />
          <span className={styles.pointBody}>
            <span className={styles.pointName}>
              <UserPlus aria-hidden="true" size={18} />
              {t('buyPage.collector.other')}
            </span>
            <span className={styles.pointLine}>{t('buyPage.collector.otherText')}</span>
          </span>
        </label>
      )}
      {isAdding && (
        <div className={styles.fields}>
          <ContactFields form={newContact.form} error={newContact.error} />
        </div>
      )}
    </fieldset>
  );
};
