import { ArrowRight, Clock, IdCard, MapPin, UserPlus } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { AccountInvite } from 'components/account-invite';
import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { withDialingCode } from 'constants/dialing-codes';
import { routes } from 'constants/routes';
import type { PickupPoint, PurchaseOptions } from 'interfaces/catalog';
import { capitalize, formatOpeningHours } from 'libs/format';
import type { CurrentUser } from 'queries/accounts';
import type { Contact } from 'queries/contacts';

import { ContactFields } from '../pickup-contacts/contact-fields';
import { useContactForm } from '../pickup-contacts/use-contact-form';
import styles from './buy.module.css';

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
  onPointChange: (pickupPointId: string | undefined) => void;
  onContactChange: (contactId: string) => void;
  onContinue: () => void;
}

const placeOf = ({ municipalityName, provinceName }: PickupPoint) =>
  `${municipalityName} (${provinceName})`;

/**
 * Paso 2: el punto de entrega (solo valen los que ofrecen todo lo elegido) y quién lo recoge,
 * de la lista del cliente o alguien nuevo, que se guarda en ella al continuar.
 */
export const PickupStep = ({
  options,
  points,
  contacts,
  user,
  productIds,
  pickupPointId,
  contactId,
  onPointChange,
  onContactChange,
  onContinue,
}: PickupStepProps) => {
  const { t, i18n } = useTranslation();
  const missing = (point: PickupPoint) => productIds.filter((id) => !point.productIds.includes(id));
  const selected = points.find(({ id }) => id === pickupPointId);
  const isPointValid = selected !== undefined && missing(selected).length === 0;

  const places = [...new Set(points.map(placeOf))].sort((a, b) => a.localeCompare(b, 'es'));
  const [place, setPlace] = useState(selected ? placeOf(selected) : '');
  const [isAdding, setIsAdding] = useState(contacts.length === 0);
  const [showErrors, setShowErrors] = useState(false);
  // Quien vive en Cuba suele recoger su propio pedido: sus datos ya salen puestos.
  const newContact = useContactForm(
    undefined,
    contacts.length === 0 && user?.countryId === 'CU'
      ? { fullName: user.fullName, phone: withDialingCode(user.phone, user.countryId) }
      : undefined,
  );
  const hasContact = isAdding || contacts.some((contact) => contact.contactId === contactId);

  const changePlace = (next: string) => {
    setPlace(next);
    // Si solo hay uno que valga, no hay nada que elegir.
    const valid = points.filter((point) => placeOf(point) === next && missing(point).length === 0);
    onPointChange(valid.length === 1 ? valid[0].id : undefined);
  };

  const productName = (id: string) =>
    t(`products.items.${options.options.find(({ productId }) => productId === id)?.slug}.name`);

  const submit = () => {
    setShowErrors(true);
    if (isAdding) {
      // Se comprueba también lo de la persona, para enseñar todos los avisos a la vez.
      if (!isPointValid) {
        void newContact.form.trigger();
        return;
      }
      void newContact.submit((saved) => {
        onContactChange(saved.contactId);
        onContinue();
      });
    } else if (isPointValid && hasContact) {
      onContinue();
    }
  };

  return (
    <form
      className={styles.stepForm}
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <SelectField
        label={t('buyPage.pickup.place')}
        placeholder={t('buyPage.pickup.placePlaceholder')}
        required
        options={places.map((value) => ({ value, label: value }))}
        value={place}
        onChange={(event) => changePlace(event.target.value)}
      />

      {place && (
        <fieldset className={styles.points}>
          <legend className={styles.legend}>{t('buyPage.pickup.point')}</legend>
          {points
            .filter((point) => placeOf(point) === place)
            .map((point) => {
              const lacking = missing(point);
              const isDisabled = lacking.length > 0;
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
                    {isDisabled && (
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
      {showErrors && !isPointValid && (
        <p className={styles.stepError} role="alert">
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
          <fieldset className={styles.points}>
            <legend className={styles.legend}>{t('buyPage.collector.title')}</legend>
            {contacts.length === 0 && (
              <p className={styles.muted}>{t('buyPage.collector.first')}</p>
            )}
            {contacts.map((contact) => (
              <label key={contact.contactId} className={styles.point}>
                <input
                  type="radio"
                  name="contact"
                  value={contact.contactId}
                  checked={!isAdding && contact.contactId === contactId}
                  onChange={() => {
                    setIsAdding(false);
                    onContactChange(contact.contactId);
                  }}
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
                <input
                  type="radio"
                  name="contact"
                  value="new"
                  checked={isAdding}
                  onChange={() => setIsAdding(true)}
                />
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
          {showErrors && !hasContact && (
            <p className={styles.stepError} role="alert">
              {t('buyPage.collector.choose')}
            </p>
          )}

          <Alert variant="info">{t('buyPage.pickup.rules')}</Alert>

          <div>
            <Button
              type="submit"
              isLoading={newContact.isSaving}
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
