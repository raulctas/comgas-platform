import { IdCard, Phone, UserPlus } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { usePageTitle } from 'hooks/use-page-title';
import { type Contact, useContacts, useDeleteContact } from 'queries/contacts';

import { CustomerOnly } from '../account/customer-only';
import { ContactFields } from './contact-fields';
import styles from './pickup-contacts.module.css';
import { useContactForm } from './use-contact-form';

const ContactForm = ({ contact, onClose }: { contact?: Contact; onClose: () => void }) => {
  const { t } = useTranslation();
  const { form, submit, isSaving, error } = useContactForm(contact);

  return (
    <form
      className={styles.form}
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        void submit(onClose);
      }}
    >
      <ContactFields form={form} error={error} />
      <div className={styles.actions}>
        <Button type="submit" isLoading={isSaving}>
          {t('contacts.save')}
        </Button>
        <Button variant="ghost" disabled={isSaving} onClick={onClose}>
          {t('contacts.cancel')}
        </Button>
      </div>
    </form>
  );
};

const ContactCard = ({ contact }: { contact: Contact }) => {
  const { t } = useTranslation();
  const [mode, setMode] = useState<'view' | 'edit' | 'delete'>('view');
  const remove = useDeleteContact(contact.contactId);
  const { fullName: name } = contact;

  return (
    <li className={styles.card}>
      <h2>{name}</h2>
      {mode === 'edit' ? (
        <ContactForm contact={contact} onClose={() => setMode('view')} />
      ) : (
        <>
          <p className={styles.line}>
            <IdCard aria-hidden="true" size={18} />
            <span className="visually-hidden">{t('contacts.nationalId')}:</span>
            {contact.nationalId}
          </p>
          <p className={styles.line}>
            <Phone aria-hidden="true" size={18} />
            <span className="visually-hidden">{t('contacts.phone')}:</span>
            {contact.phone}
          </p>
          {mode === 'delete' && <p>{t('contacts.deleteConfirm', { name })}</p>}
          {remove.isError && <Alert variant="error">{t('contacts.deleteError')}</Alert>}
          <div className={styles.actions}>
            {mode === 'view' ? (
              <>
                <Button
                  variant="outline"
                  aria-label={t('contacts.editFor', { name })}
                  onClick={() => setMode('edit')}
                >
                  {t('contacts.edit')}
                </Button>
                <Button
                  variant="ghost"
                  aria-label={t('contacts.deleteFor', { name })}
                  onClick={() => setMode('delete')}
                >
                  {t('contacts.delete')}
                </Button>
              </>
            ) : (
              <>
                <Button isLoading={remove.isPending} onClick={() => remove.mutate()}>
                  {t('contacts.deleteYes')}
                </Button>
                <Button
                  variant="ghost"
                  disabled={remove.isPending}
                  onClick={() => {
                    remove.reset();
                    setMode('view');
                  }}
                >
                  {t('contacts.cancel')}
                </Button>
              </>
            )}
          </div>
        </>
      )}
    </li>
  );
};

const ContactsList = () => {
  const { t } = useTranslation();
  usePageTitle(t('contacts.title'));
  const contacts = useContacts();
  const [isAdding, setIsAdding] = useState(false);

  return (
    <div className={styles.page}>
      <h1>{t('contacts.title')}</h1>
      <p className={styles.lead}>{t('contacts.lead')}</p>
      {contacts.isPending && <PageLoader label={t('common.loading')} />}
      {contacts.isError && !contacts.data && (
        <Alert variant="error">{t('contacts.loadError')}</Alert>
      )}
      {contacts.data && (
        <>
          {contacts.data.length === 0 ? (
            <p>{t('contacts.empty')}</p>
          ) : (
            <ul className={styles.list}>
              {contacts.data.map((contact) => (
                <ContactCard key={contact.contactId} contact={contact} />
              ))}
            </ul>
          )}
          {isAdding ? (
            <section className={`${styles.card} ${styles.new}`} aria-labelledby="new-contact">
              <h2 id="new-contact">{t('contacts.new')}</h2>
              <ContactForm onClose={() => setIsAdding(false)} />
            </section>
          ) : (
            <div>
              <Button
                iconStart={<UserPlus aria-hidden="true" size={18} />}
                onClick={() => setIsAdding(true)}
              >
                {t('contacts.add')}
              </Button>
            </div>
          )}
        </>
      )}
    </div>
  );
};

/** /account/contacts: quién puede recoger en Cuba los pedidos del cliente. */
export const PickupContacts = () => (
  <CustomerOnly>
    <ContactsList />
  </CustomerOnly>
);
