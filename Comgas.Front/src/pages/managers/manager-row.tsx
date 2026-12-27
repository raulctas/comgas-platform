import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { type BadgeTone, Badge, PanelItem, panelStyles } from 'components/panel';
import type { AccountAction, Manager, ManagerStatus } from 'interfaces/people';
import { formatDateTime } from 'libs/format';
import { AccountActions } from 'pages/people';

import { ManagerForm } from './manager-form';

const TONES: Record<ManagerStatus, BadgeTone> = {
  Active: 'success',
  Invited: 'info',
  Inactive: 'neutral',
};

/** Con la propia cuenta solo se corrigen los datos: así siempre queda un administrador. */
const actionsOf = (manager: Manager, isSelf: boolean): AccountAction[] => {
  if (isSelf) {
    return [];
  }
  if (manager.status === 'Inactive') {
    return ['unblock', 'delete'];
  }
  return [
    ...(manager.status === 'Invited' ? (['resendInvitation'] as const) : []),
    ...(manager.isTwoFactorEnabled ? (['disableTwoFactor'] as const) : []),
    'block',
    'delete',
  ];
};

/** Alguien del equipo, con lo que se puede hacer con su cuenta. */
export const ManagerRow = ({
  manager,
  isSelf,
  onNotice,
}: {
  manager: Manager;
  isSelf: boolean;
  onNotice: (text: string | null) => void;
}) => {
  const { t, i18n } = useTranslation();
  const [isEditing, setIsEditing] = useState(false);
  const { status, fullName: name } = manager;

  return (
    <PanelItem
      title={isSelf ? `${name} (${t('managers.you')})` : name}
      details={
        <>
          <span className={panelStyles.links}>
            <a href={`mailto:${manager.email}`}>{manager.email}</a>
          </span>
          <span className={panelStyles.meta}>
            {t(`managers.roles.${manager.role}`)}
            {manager.pickupPoints.map(({ name: point }) => ` · ${point}`)}
          </span>
          <span className={panelStyles.meta}>
            {manager.lastLoginAt
              ? t('managers.lastLogin', {
                  date: formatDateTime(manager.lastLoginAt, i18n.language),
                })
              : t('managers.neverLoggedIn')}
            {manager.isTwoFactorEnabled && ` · ${t('managers.twoFactor')}`}
          </span>
          {manager.role === 'Manager' && manager.pickupPoints.length === 0 && (
            <span className={panelStyles.warning}>{t('managers.withoutPoint')}</span>
          )}
        </>
      }
      aside={<Badge tone={TONES[status]}>{t(`managers.status.${status}`)}</Badge>}
    >
      {isEditing ? (
        <ManagerForm
          manager={manager}
          isSelf={isSelf}
          onClose={() => setIsEditing(false)}
          onSaved={(saved) => {
            setIsEditing(false);
            onNotice(t('people.saved', { name: saved }));
          }}
        />
      ) : (
        <AccountActions
          group="staff-members"
          userId={manager.userId}
          name={name}
          actions={actionsOf(manager, isSelf)}
          onEdit={() => {
            onNotice(null);
            setIsEditing(true);
          }}
          onStart={() => onNotice(null)}
          onDone={(action) => onNotice(t(`people.done.${action}`, { name }))}
        />
      )}
    </PanelItem>
  );
};
