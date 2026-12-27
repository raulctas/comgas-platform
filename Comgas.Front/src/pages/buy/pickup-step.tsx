import { ArrowRight, Clock, MapPin } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { AccountInvite } from 'components/account-invite';
import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { withDialingCode } from 'constants/dialing-codes';
import { routes } from 'constants/routes';
import { useFirstError } from 'hooks/use-first-error';
import type { PickupPoint, PurchaseOptions } from 'interfaces/catalog';
import { capitalize, formatOpeningHours, localized } from 'libs/format';
import type { CurrentUser } from 'queries/accounts';
import type { Contact } from 'queries/contacts';

import { useContactForm } from '../pickup-contacts/use-contact-form';
import styles from './buy.module.css';
import { PersonPicker } from './person-picker';

interface PickupStepProps {
  options: PurchaseOptions;
  points: PickupPoint[];
  contacts: Contact[];
  /** null sin sesión: en vez de quién recoge, invita a crear la cuenta. */
  user: CurrentUser | null;
  /** Servicios elegidos: el punto tiene que ofrecerlos todos. */
  productIds: string[];
  pickupPointId?: string;
  contactId?: string;
  /** Quien va en su lugar, si no puede ir. */
  messengerContactId?: string;
  onPointChange: (pickupPointId: string | undefined) => void;
  onContactChange: (contactId: string) => void;
  onMessengerChange: (contactId: string | undefined) => void;
  onContinue: () => void;
}

const placeOf = ({ municipalityName, provinceName }: PickupPoint) =>
  `${municipalityName} (${provinceName})`;

/**
 * Paso 2: el punto de entrega (solo valen los que ofrecen todo lo elegido) y quién lo recoge,
 * de la lista del cliente o alguien nuevo, que se guarda en ella al continuar. Si esa persona no
 * puede ir, también el mensajero que va en su lugar.
 */
export const PickupStep = ({
  options,
  points,
  contacts,
  user,
  productIds,
  pickupPointId,
  contactId,
  messengerContactId,
  onPointChange,
  onContactChange,
  onMessengerChange,
  onContinue,
}: PickupStepProps) => {
  const { t, i18n } = useTranslation();
  const missing = (point: PickupPoint) => productIds.filter((id) => !point.productIds.includes(id));
  const soldOut = (point: PickupPoint) =>
    productIds.filter((id) => point.soldOutProductIds.includes(id));
  const canCollect = (point: PickupPoint) =>
    missing(point).length === 0 && soldOut(point).length === 0;
  const selected = points.find(({ id }) => id === pickupPointId);
  const isPointValid = selected !== undefined && canCollect(selected);

  const places = [...new Set(points.map(placeOf))].sort((a, b) => a.localeCompare(b, 'es'));
  const [place, setPlace] = useState(selected ? placeOf(selected) : '');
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

  const changePlace = (next: string) => {
    setPlace(next);
    // Si solo hay uno que valga, no hay nada que elegir.
    const valid = points.filter((point) => placeOf(point) === next && canCollect(point));
    onPointChange(valid.length === 1 ? valid[0].id : undefined);
  };

  const productName = (id: string) =>
    localized(options.options.find(({ productId }) => productId === id)!.name, i18n.language);

  const submit = async () => {
    setShowErrors(true);
    // Se comprueba todo antes de guardar a nadie, para enseñar todos los avisos a la vez.
    const checks = await Promise.all([
      !isAdding || newContact.form.trigger(),
      !isAddingMessenger || newMessenger.form.trigger(),
    ]);
    if (!isPointValid || !hasContact || !isMessengerValid || checks.includes(false)) {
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
      <SelectField
        label={t('buyPage.pickup.place')}
        placeholder={t('buyPage.pickup.placePlaceholder')}
        required
        options={places.map((value) => ({ value, label: value }))}
        value={place}
        error={showErrors && !place && t('buyPage.pickup.choosePlace')}
        onChange={(event) => changePlace(event.target.value)}
      />

      {place && (
        <fieldset className={styles.points}>
          <legend className={styles.legend}>{t('buyPage.pickup.point')}</legend>
          {points
            .filter((point) => placeOf(point) === place)
            .map((point) => {
              const lacking = missing(point);
              const exhausted = soldOut(point);
              const isDisabled = !canCollect(point);
              return (
                <label
                  key={point.id}
                  className={`${styles.point} ${isDisabled ? styles.pointDisabled : ''}`}
                >
                  <input
                    type="radio"
                    name="pickupPoint"
                    value={point.id}
                    checked={!isDisabled && point.id === pickupPointId}
                    disabled={isDisabled}
                    onChange={() => onPointChange(point.id)}
                  />
                  <span className={styles.pointBody}>
                    <span className={styles.pointName}>
                      {point.name}
                      {point.id === options.suggestedPickupPointId && (
                        <span className={styles.badge}>{t('buyPage.pickup.last')}</span>
                      )}
                    </span>
                    <span className={styles.pointLine}>
                      <MapPin aria-hidden="true" size={16} />
                      {point.address}
                    </span>
                    <span className={styles.pointLine}>
                      <Clock aria-hidden="true" size={16} />
                      {formatOpeningHours(point.openingHours, i18n.language)
                        .map((line) =>
                          t('pickupPoints.hoursLine', {
                            days: capitalize(line.days, i18n.language),
                            opensAt: line.opensAt,
                            closesAt: line.closesAt,
                          }),
                        )
                        .join(' · ')}{' '}
                      {t('common.cubaTime')}
                    </span>
                    {exhausted.length > 0 && (
                      <span className={styles.pointMissing}>
                        {t('buyPage.pickup.soldOut', {
                          services: new Intl.ListFormat(i18n.language).format(
                            exhausted.map(productName),
                          ),
                        })}
                      </span>
                    )}
                    {lacking.length > 0 && (
                      <span className={styles.pointMissing}>
                        {t('buyPage.pickup.missing', {
                          services: new Intl.ListFormat(i18n.language).format(
                            lacking.map(productName),
                          ),
                        })}
                      </span>
                    )}
                  </span>
                </label>
              );
            })}
        </fieldset>
      )}
      {showErrors && place && !isPointValid && (
        <p className={styles.stepError} role="alert" tabIndex={-1}>
          {t('buyPage.pickup.choose')}
        </p>
      )}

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
