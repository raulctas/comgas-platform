import { CircleUserRound } from 'lucide-react';
import { useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router-dom';

import { accountNavItems } from 'constants/account-nav';
import { routes } from 'constants/routes';
import { useCurrentUser, useLogout } from 'queries/accounts';

import styles from './account-menu.module.css';

type AccountMenuProps = {
  /** dark: sobre la barra marino de la cabecera y del panel. */
  tone?: 'light' | 'dark';
};

/**
 * Icono de la cuenta. Sin sesión lleva al acceso; con sesión abre un menú con quién ha
 * entrado, sus menús según el rol y el botón para salir. Se cierra con Escape, al pulsar
 * fuera o al navegar.
 */
export const AccountMenu = ({ tone = 'light' }: AccountMenuProps) => {
  const { t } = useTranslation();
  const location = useLocation();
  const user = useCurrentUser();
  const logout = useLogout();
  const [isOpen, setIsOpen] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const buttonRef = useRef<HTMLButtonElement>(null);
  const menuId = useId();

  useEffect(() => {
    setIsOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    if (!isOpen) {
      return undefined;
    }
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setIsOpen(false);
        buttonRef.current?.focus();
      }
    };
    const handlePointerDown = (event: MouseEvent) => {
      if (!rootRef.current?.contains(event.target as Node)) {
        setIsOpen(false);
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    document.addEventListener('mousedown', handlePointerDown);
    return () => {
      document.removeEventListener('keydown', handleKeyDown);
      document.removeEventListener('mousedown', handlePointerDown);
    };
  }, [isOpen]);

  const triggerClass = `${styles.trigger} ${styles[tone]}`;

  if (!user.data) {
    return (
      <Link to={routes.login} className={triggerClass} aria-label={t('accountArea.signIn')}>
        <CircleUserRound aria-hidden="true" size={24} />
      </Link>
    );
  }

  const { fullName, email, role } = user.data;

  return (
    <div ref={rootRef} className={styles.root}>
      <button
        ref={buttonRef}
        type="button"
        className={`${triggerClass} ${isOpen ? styles.open : ''}`}
        aria-expanded={isOpen}
        aria-controls={menuId}
        aria-label={t('accountArea.openMenu', { name: fullName })}
        onClick={() => setIsOpen((current) => !current)}
      >
        <CircleUserRound aria-hidden="true" size={24} />
      </button>
      {isOpen && (
        <div id={menuId} className={styles.panel}>
          <div className={styles.who}>
            <strong>{fullName}</strong>
            <span>{email}</span>
            <span className={styles.role}>{t(`accountArea.roles.${role}`)}</span>
          </div>
          <nav aria-label={t('accountArea.title')}>
            <ul className={styles.items}>
              {accountNavItems(role).map((item) => (
                <li key={item.to}>
                  <Link to={item.to} className={styles.item}>
                    {t(`accountArea.nav.${item.labelKey}`)}
                  </Link>
                </li>
              ))}
            </ul>
          </nav>
          <button
            type="button"
            className={styles.logout}
            onClick={() => logout.mutate(undefined, { onSuccess: () => setIsOpen(false) })}
            disabled={logout.isPending}
          >
            {t('accountArea.logout')}
          </button>
        </div>
      )}
    </div>
  );
};
