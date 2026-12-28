import { UserPlus, Users } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { PanelEmpty, PanelItem, PanelPage, PanelSection, panelStyles } from 'components/panel';
import { usePageTitle } from 'hooks/use-page-title';
import { phoneHref } from 'libs/format';
import { type Contact, useContacts, useDeleteContact } from 'queries/contacts';

import { CustomerOnly } from '../account/customer-only';
import { ContactFields } from './contact-fields';
import { useContactForm } from './use-contact-form';

const ContactForm = ({ contact, onClose }: { contact?: Contact; onClose: () => void }) => {
  const { t } = useTranslation();
  const { form, submit, isSaving, error } = useContactForm(contact);

  return (
    <form
      className={panelStyles.form}
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        void submit(onClose);
      }}
    >
      <ContactFields form={form} error={error} />
      <div className={panelStyles.actions}>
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
    <PanelItem
      title={name}
      details={
        mode !== 'edit' && (
          <>
            <span className={panelStyles.meta}>
              {t('contacts.nationalId')}: {contact.nationalId}
            </span>
            <span className={panelStyles.links}>
              <a href={phoneHref(contact.phone)}>{contact.phone}</a>
            </span>
          </>
        )
      }
    >
      {mode === 'edit' ? (
        <ContactForm contact={contact} onClose={() => setMode('view')} />
      ) : (
        <>
          {mode === 'delete' && <p>{t('contacts.deleteConfirm', { name })}</p>}
          {remove.isError && <Alert variant="error">{t('contacts.deleteError')}</Alert>}
          <div className={panelStyles.actions}>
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
                  variant="outline"
                  aria-label={t('contacts.deleteFor', { name })}
                  onClick={() => setMode('delete')}
                >
                  {t('contacts.delete')}
                </Button>
              </>
            ) : (
              <>
                <Button
                  variant="danger"
                  isLoading={remove.isPending}
                  onClick={() => remove.mutate()}
                >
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
    </PanelItem>
  );
};

const ContactsList = () => {
  const { t } = useTranslation();
  usePageTitle(t('contacts.title'));
  const contacts = useContacts();
  const [isAdding, setIsAdding] = useState(false);

  return (
    <PanelPage
      title={t('contacts.title')}
      lead={t('contacts.lead')}
      action={
        contacts.data &&
        !isAdding && (
          <Button iconStart={<UserPlus aria-hidden="true" />} onClick={() => setIsAdding(true)}>
            {t('contacts.add')}
          </Button>
        )
      }
    >
      {isAdding && (
        <PanelSection title={t('contacts.new')}>
          <ContactForm onClose={() => setIsAdding(false)} />
        </PanelSection>
      )}
      {contacts.isPending && <PageLoader label={t('common.loading')} />}
      {contacts.isError && !contacts.data && (
        <Alert variant="error">{t('contacts.loadError')}</Alert>
      )}
      {contacts.data?.length === 0 && <PanelEmpty icon={<Users />} title={t('contacts.empty')} />}
      {contacts.data && contacts.data.length > 0 && (
        <ul className={panelStyles.list}>
          {contacts.data.map((contact) => (
            <ContactCard key={contact.contactId} contact={contact} />
          ))}
        </ul>
      )}
    </PanelPage>
  );
};

/** /account/contacts: quién puede recoger en Cuba los pedidos del cliente. */
export const PickupContacts = () => (
  <CustomerOnly>
    <ContactsList />
  </CustomerOnly>
);
