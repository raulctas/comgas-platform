import { ArrowRight } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { AccountInvite } from 'components/account-invite';
import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { withDialingCode } from 'constants/dialing-codes';
import { routes } from 'constants/routes';
import { useFirstError } from 'hooks/use-first-error';
import type { CurrentUser } from 'queries/accounts';
import type { Contact } from 'queries/contacts';

import { useContactForm } from '../pickup-contacts/use-contact-form';
import styles from './buy.module.css';
import { PersonPicker } from './person-picker';

interface CollectorStepProps {
  contacts: Contact[];
  /** null sin sesión: en vez de quién recoge, invita a crear la cuenta. */
  user: CurrentUser | null;
  contactId?: string;
  /** Quien va en su lugar, si no puede ir. */
  messengerContactId?: string;
  onContactChange: (contactId: string) => void;
  onMessengerChange: (contactId: string | undefined) => void;
  onContinue: () => void;
}

/**
 * Paso 2: quién lo recoge, de la lista del cliente o alguien nuevo, que se guarda en ella al continuar. Si esa
 * persona no puede ir, también el mensajero que va en su lugar.
 */
export const CollectorStep = ({
  contacts,
  user,
  contactId,
  messengerContactId,
  onContactChange,
  onMessengerChange,
  onContinue,
}: CollectorStepProps) => {
  const { t } = useTranslation();
  const [isAdding, setIsAdding] = useState(contacts.length === 0);
  const [showErrors, setShowErrors] = useState(false);
  const { formRef, goToFirstError } = useFirstError();
  // Quien vive en Cuba suele recoger su propio pedido: sus datos ya salen puestos.
  const newContact = useContactForm(
    undefined,
    contacts.length === 0 && user?.countryId === 'CU'
      ? { fullName: user.fullName, phone: withDialingCode(user.phone, user.countryId) }
      : undefined,
  );
  const newMessenger = useContactForm();
  const [hasMessenger, setHasMessenger] = useState(messengerContactId !== undefined);
  const [wantsNewMessenger, setWantsNewMessenger] = useState(false);
  // El mensajero es otra persona.
  const messengers = contacts.filter((contact) => isAdding || contact.contactId !== contactId);
  const isAddingMessenger = hasMessenger && (wantsNewMessenger || messengers.length === 0);
  const isMessengerValid =
    !hasMessenger ||
    isAddingMessenger ||
    messengers.some((contact) => contact.contactId === messengerContactId);
  const hasContact = isAdding || contacts.some((contact) => contact.contactId === contactId);

  // Guardar a alguien también puede fallar (un carné repetido, por ejemplo).
  const saveError = newContact.error ?? newMessenger.error;
  useEffect(() => {
    if (saveError) goToFirstError();
  }, [saveError, goToFirstError]);

  const submit = async () => {
    setShowErrors(true);
    // Se comprueba todo antes de guardar a nadie, para enseñar todos los avisos a la vez.
    const checks = await Promise.all([
      !isAdding || newContact.form.trigger(),
      !isAddingMessenger || newMessenger.form.trigger(),
    ]);
    if (!hasContact || !isMessengerValid || checks.includes(false)) {
      goToFirstError();
      return;
    }

    const saveMessenger = () => {
      if (!isAddingMessenger) {
        onContinue();
        return;
      }
      void newMessenger.submit((saved) => {
        onMessengerChange(saved.contactId);
        onContinue();
      });
    };
    if (!isAdding) {
      saveMessenger();
      return;
    }
    void newContact.submit((saved) => {
      onContactChange(saved.contactId);
      // Ya está en la lista: si falla el mensajero, no se vuelve a guardar.
      setIsAdding(false);
      saveMessenger();
    });
  };

  return (
    <form
      ref={formRef}
      className={styles.stepForm}
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        void submit();
      }}
    >
      {!user ? (
        <AccountInvite
          title={t('buyPage.account.title')}
          text={t('buyPage.account.text')}
          next={routes.buy}
        />
      ) : (
        <>
          <PersonPicker
            name="contact"
            title={t('buyPage.collector.title')}
            emptyText={t('buyPage.collector.first')}
            contacts={contacts}
            contactId={contactId}
            isAdding={isAdding}
            newContact={newContact}
            onChoose={(id) => {
              setIsAdding(false);
              onContactChange(id);
            }}
            onAdd={() => setIsAdding(true)}
          />
          {showErrors && !hasContact && (
            <p className={styles.stepError} role="alert" tabIndex={-1}>
              {t('buyPage.collector.choose')}
            </p>
          )}

          <CheckboxField
            label={t('buyPage.messenger.toggle')}
            hint={t('buyPage.messenger.hint')}
            checked={hasMessenger}
            onChange={(event) => {
              setHasMessenger(event.target.checked);
              if (!event.target.checked) onMessengerChange(undefined);
            }}
          />
          {hasMessenger && (
            <PersonPicker
              name="messenger"
              title={t('buyPage.messenger.title')}
              emptyText={t('buyPage.messenger.first')}
              contacts={messengers}
              contactId={messengerContactId}
              isAdding={isAddingMessenger}
              newContact={newMessenger}
              onChoose={(id) => {
                setWantsNewMessenger(false);
                onMessengerChange(id);
              }}
              onAdd={() => setWantsNewMessenger(true)}
            />
          )}
          {showErrors && !isMessengerValid && (
            <p className={styles.stepError} role="alert" tabIndex={-1}>
              {t('buyPage.messenger.choose')}
            </p>
          )}

          <Alert variant="info">{t('buyPage.pickup.rules')}</Alert>

          <div>
            <Button
              type="submit"
              isLoading={newContact.isSaving || newMessenger.isSaving}
              iconEnd={<ArrowRight aria-hidden="true" size={18} />}
            >
              {t('buyPage.continue')}
            </Button>
          </div>
        </>
      )}
    </form>
  );
};
