import { useState } from 'react';
import { UserPlus, Users } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import {
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelPage,
  PanelSection,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { usePageTitle } from 'hooks/use-page-title';
import { MANAGER_STATUSES } from 'interfaces/people';
import { StaffOnly } from 'pages/managed-orders';
import { useCurrentUser } from 'queries/accounts';
import { useManagers } from 'queries/people';

import { ManagerForm } from './manager-form';
import { ManagerRow } from './manager-row';

/** Sin mayúsculas ni acentos: «Pérez» también sale con «perez». */
const plain = (text: string) =>
  text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase();

const ManagersList = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const search = (params.get('search') ?? '').trim();
  const status = MANAGER_STATUSES.find((item) => item === params.get('status'));
  const isFiltered = Boolean(search || status);
  const userId = useCurrentUser().data?.userId;
  const managers = useManagers();
  const [isAdding, setIsAdding] = useState(false);
  /** Cómo fue lo último que se hizo. */
  const [notice, setNotice] = useState<string | null>(null);
  usePageTitle(t('managers.title'));

  const found = managers.data?.filter(
    (manager) =>
      (!status || manager.status === status) &&
      plain(`${manager.fullName} ${manager.email}`).includes(plain(search)),
  );

  const goTo = (next: { search?: string; status?: string }) => {
    const query = new URLSearchParams();
    const values = { search: next.search ?? search, status: next.status ?? status };
    Object.entries(values).forEach(([key, value]) => value && query.set(key, value));
    setParams(query);
  };

  return (
    <PanelPage
      title={t('managers.title')}
      action={
        !isAdding && (
          <Button
            iconStart={<UserPlus aria-hidden="true" />}
            onClick={() => {
              setNotice(null);
              setIsAdding(true);
            }}
          >
            {t('managers.add')}
          </Button>
        )
      }
    >
      {isAdding && (
        <PanelSection title={t('managers.new')}>
          <ManagerForm
            onClose={() => setIsAdding(false)}
            onSaved={(name) => {
              setIsAdding(false);
              setNotice(t('people.invited', { name }));
            }}
          />
        </PanelSection>
      )}
      <PanelFilters
        search={{
          label: t('managers.search'),
          value: search,
          maxLength: 60,
          onSearch: (text) => goTo({ search: text }),
        }}
      >
        <SelectField
          label={t('managedOrders.filters.status')}
          placeholder={t('managedOrders.filters.all')}
          value={status ?? ''}
          options={MANAGER_STATUSES.map((value) => ({
            value,
            label: t(`managers.status.${value}`),
          }))}
          onChange={(event) => goTo({ status: event.target.value })}
        />
      </PanelFilters>
      {notice && <Alert variant="success">{notice}</Alert>}
      {managers.isPending && <PageLoader label={t('managers.loading')} />}
      {managers.isError && <Alert variant="error">{t('managers.error')}</Alert>}
      {found?.length === 0 && (
        <PanelEmpty
          icon={<Users />}
          title={t(isFiltered ? 'managers.notFound' : 'managers.empty')}
          onClear={isFiltered ? () => goTo({ search: '', status: '' }) : undefined}
        />
      )}
      {found && found.length > 0 && (
        <>
          <PanelCount>{t('managers.count', { count: found.length })}</PanelCount>
          <ul className={panelStyles.list}>
            {found.map((manager) => (
              <ManagerRow
                key={manager.userId}
                manager={manager}
                isSelf={manager.userId === userId}
                onNotice={setNotice}
              />
            ))}
          </ul>
        </>
      )}
    </PanelPage>
  );
};

/** /account/managers: gestores y administradores (solo administradores). */
export const Managers = () => (
  <StaffOnly roles={['Administrator']}>
    <ManagersList />
  </StaffOnly>
);
