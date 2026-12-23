import { LogIn, UserPlus } from 'lucide-react';
import { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { withNext } from 'libs/next-path';
import { CurrentUser, useCurrentUser } from 'queries/accounts';

import styles from './account-gate.module.css';

interface AccountGateProps {
  title: string;
  text: string;
  /** Lo que ve un cliente con la sesión iniciada. */
  children: (user: CurrentUser) => ReactNode;
}

/**
 * Lo que exige la cuenta de un cliente (contratar y comprar): sin sesión, invita a crear la
 * cuenta o a entrar y vuelve aquí después; con la de un gestor, avisa.
 */
export const AccountGate = ({ title, text, children }: AccountGateProps) => {
  const { t } = useTranslation();
  const { pathname, search } = useLocation();
  const user = useCurrentUser();

  if (user.isPending) {
    return <Spinner label={t('common.loading')} />;
  }

  if (!user.data) {
    const next = `${pathname}${search}`;
    return (
      <Alert variant="info" title={title}>
        <p>{text}</p>
        <div className={styles.actions}>
          <ButtonLink
            to={withNext(routes.signup, next)}
            iconStart={<UserPlus aria-hidden="true" size={18} />}
          >
            {t('accountGate.signup')}
          </ButtonLink>
          <ButtonLink
            to={withNext(routes.login, next)}
            variant="secondary"
            iconStart={<LogIn aria-hidden="true" size={18} />}
          >
            {t('accountGate.login')}
          </ButtonLink>
        </div>
      </Alert>
    );
  }

  if (user.data.role !== 'Customer') {
    return <Alert variant="warning">{t('accountGate.onlyCustomers')}</Alert>;
  }

  return children(user.data);
};
