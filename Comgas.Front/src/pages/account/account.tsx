import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate } from 'react-router-dom';

import { routes } from 'constants/routes';
import { Button } from 'components/button';
import { PanelPage, PanelSection, panelStyles } from 'components/panel';
import { usePageTitle } from 'hooks/use-page-title';
import { formatLanguage } from 'libs/format';
import { useCurrentUser } from 'queries/accounts';

import { EmailConfirmationNotice } from './email-confirmation-notice';
import { ProfileForm } from './profile-form';
import { TwoFactorSetupCard } from './two-factor-setup-card';

/**
 * /account: Mi cuenta, para clientes, gestores y administradores. Sin sesión, al acceso. Un
 * administrador sin doble factor lo activa aquí antes de nada.
 */
export const Account = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('accountArea.title'));
  const user = useCurrentUser();
  const [isEditing, setIsEditing] = useState(false);

  if (user.isPending) {
    return null;
  }

  if (!user.data) {
    return <Navigate to={routes.login} replace />;
  }

  const {
    fullName,
    email,
    role,
    languageCode,
    isTwoFactorEnabled,
    twoFactorSetupRequired,
    isEmailConfirmed,
    phone,
    countryId,
  } = user.data;
  const languageName = formatLanguage(languageCode, i18n.language);

  const isCustomer = role === 'Customer';

  return (
    <PanelPage title={t('accountArea.title')} lead={t('accountPage.hello', { name: fullName })}>
      {twoFactorSetupRequired && <TwoFactorSetupCard />}
      {isCustomer && !isEmailConfirmed && <EmailConfirmationNotice email={email} />}
      <PanelSection title={t('accountPage.details.title')}>
        {isEditing ? (
          <ProfileForm user={user.data} onClose={() => setIsEditing(false)} />
        ) : (
          <>
            <dl className={panelStyles.data}>
              <div>
                <dt>{t('accountPage.details.name')}</dt>
                <dd>{fullName}</dd>
              </div>
              <div>
                <dt>{t('accountPage.details.email')}</dt>
                <dd>{email}</dd>
              </div>
              {isCustomer ? (
                <>
                  <div>
                    <dt>{t('signupPage.phone')}</dt>
                    <dd>{phone || t('accountPage.details.none')}</dd>
                  </div>
                  <div>
                    <dt>{t('signupPage.country')}</dt>
                    <dd>
                      {countryId
                        ? new Intl.DisplayNames([i18n.language], { type: 'region' }).of(countryId)
                        : t('accountPage.details.none')}
                    </dd>
                  </div>
                </>
              ) : (
                <div>
                  <dt>{t('accountPage.details.role')}</dt>
                  <dd>{t(`accountArea.roles.${role}`)}</dd>
                </div>
              )}
              <div>
                <dt>{t('accountPage.details.language')}</dt>
                <dd>{languageName}</dd>
              </div>
              {!isCustomer && (
                <div>
                  <dt>{t('accountPage.details.twoFactor')}</dt>
                  <dd>
                    {t(
                      isTwoFactorEnabled
                        ? 'accountPage.details.enabled'
                        : 'accountPage.details.disabled',
                    )}
                  </dd>
                </div>
              )}
            </dl>
            {/* A un administrador le corrige los datos la página del equipo. */}
            {role !== 'Administrator' && (
              <div className={panelStyles.actions}>
                <Button variant="outline" onClick={() => setIsEditing(true)}>
                  {t('accountPage.details.edit')}
                </Button>
              </div>
            )}
          </>
        )}
      </PanelSection>
    </PanelPage>
  );
};
