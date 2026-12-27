import {
  ChartColumn,
  CircleHelp,
  CircleUserRound,
  LogOut,
  Package,
  Tag,
  User,
  Users,
  X,
} from 'lucide-react';
import { useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router-dom';

import { accountMenuGroups, AccountMenuGroup } from 'constants/account-menu';
import { routes } from 'constants/routes';
import { useCurrentUser, useLogout } from 'queries/accounts';

import styles from './account-menu.module.css';

const GROUP_ICONS: Record<AccountMenuGroup['key'], typeof Package> = {
  orders: Package,
  customers: Users,
  sales: ChartColumn,
  catalog: Tag,
  people: Users,
  account: User,
  help: CircleHelp,
};

/**
 * Cuenta en la cabecera. Sin sesión, un icono que lleva al acceso. Con sesión, la inicial y el
 * nombre; al pulsarlo se abre a la derecha el panel «Mi cuenta» con las opciones del rol,
 * agrupadas, y «Cerrar sesión». Se cierra con Escape, con la X, al pulsar fuera o al navegar.
 */
export const AccountMenu = () => {
  const { t } = useTranslation();
  const location = useLocation();
  const user = useCurrentUser();
  const logout = useLogout();
  const [isOpen, setIsOpen] = useState(false);
  const buttonRef = useRef<HTMLButtonElement>(null);
  const closeRef = useRef<HTMLButtonElement>(null);
  const titleId = useId();

  useEffect(() => {
    setIsOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    if (!isOpen) {
      return undefined;
    }
    closeRef.current?.focus();
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setIsOpen(false);
        buttonRef.current?.focus();
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [isOpen]);

  if (!user.data) {
    return (
      <Link to={routes.login} className={styles.trigger} aria-label={t('accountArea.signIn')}>
        <CircleUserRound aria-hidden="true" size={24} />
      </Link>
    );
  }

  const { fullName, email, role } = user.data;
  const firstName = fullName.split(' ')[0];
  const close = () => {
    setIsOpen(false);
    buttonRef.current?.focus();
  };

  return (
    <>
      <button
        ref={buttonRef}
        type="button"
        className={styles.trigger}
        aria-haspopup="dialog"
        aria-expanded={isOpen}
        aria-label={t('accountArea.openMenu', { name: fullName })}
        onClick={() => setIsOpen(true)}
      >
        <span className={styles.avatar} aria-hidden="true">
          {firstName.charAt(0).toUpperCase()}
        </span>
        <span className={styles.name} aria-hidden="true">
          {firstName}
        </span>
      </button>
      {isOpen && (
        <div className={styles.overlay}>
          <button
            type="button"
            className={styles.backdrop}
            aria-label={t('accountArea.close')}
            tabIndex={-1}
            onClick={close}
          />
          <div className={styles.drawer} role="dialog" aria-modal="true" aria-labelledby={titleId}>
            <div className={styles.drawerHeader}>
              <h2 id={titleId}>{t('accountArea.title')}</h2>
              <button
                ref={closeRef}
                type="button"
                className={styles.close}
                aria-label={t('accountArea.close')}
                onClick={close}
              >
                <X aria-hidden="true" size={22} />
              </button>
            </div>
            <div className={styles.who}>
              <strong>{fullName}</strong>
              <span>{email}</span>
              <span className={styles.role}>{t(`accountArea.roles.${role}`)}</span>
            </div>
            <nav aria-label={t('accountArea.title')} className={styles.groups}>
              {accountMenuGroups(role).map((group) => {
                const Icon = GROUP_ICONS[group.key];
                return (
                  <section key={group.key} className={styles.group}>
                    <h3>
                      <Icon aria-hidden="true" size={20} />
                      {t(`accountArea.groups.${group.key}`)}
                    </h3>
                    <ul>
                      {group.items.map((item) =>
                        item.to ? (
                          <li key={item.labelKey}>
                            <Link to={item.to} className={styles.item}>
                              {t(`accountArea.items.${item.labelKey}`)}
                            </Link>
                          </li>
                        ) : (
                          <li key={item.labelKey} className={styles.soon}>
                            {t(`accountArea.items.${item.labelKey}`)}
                            <span>{t('accountArea.soon')}</span>
                          </li>
                        ),
                      )}
                    </ul>
                  </section>
                );
              })}
            </nav>
            <button
              type="button"
              className={styles.logout}
              onClick={() => logout.mutate(undefined, { onSuccess: () => setIsOpen(false) })}
              disabled={logout.isPending}
            >
              <LogOut aria-hidden="true" size={20} />
              {t('accountArea.logout')}
            </button>
          </div>
        </div>
      )}
    </>
  );
};
