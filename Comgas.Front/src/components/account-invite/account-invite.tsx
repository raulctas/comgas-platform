import { LogIn, UserPlus } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import { withNext } from 'libs/next-path';

import styles from './account-invite.module.css';

interface AccountInviteProps {
  title: string;
  text: string;
  /** Adónde se vuelve después de entrar o de crear la cuenta. */
  next: string;
}

/** Invita a crear la cuenta o a entrar, y vuelve a `next` después. */
export const AccountInvite = ({ title, text, next }: AccountInviteProps) => {
  const { t } = useTranslation();

  return (
    <Alert variant="info" title={title}>
      <p>{text}</p>
      <div className={styles.actions}>
        <ButtonLink
          to={withNext(routes.signup, next)}
          iconStart={<UserPlus aria-hidden="true" size={18} />}
        >
          {t('accountInvite.signup')}
        </ButtonLink>
        <ButtonLink
          to={withNext(routes.login, next)}
          variant="secondary"
          iconStart={<LogIn aria-hidden="true" size={18} />}
        >
          {t('accountInvite.login')}
        </ButtonLink>
      </div>
    </Alert>
  );
};
