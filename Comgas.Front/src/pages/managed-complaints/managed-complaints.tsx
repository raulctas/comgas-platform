import { MessageSquare } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import {
  Pager,
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelPage,
  PanelSection,
  panelStyles,
} from 'components/panel';
import { SelectField } from 'components/select-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { COMPLAINT_STATUSES, type PointComplaints } from 'interfaces/complaints';
import { StaffOnly } from 'pages/managed-orders';
import { DEFAULT_PERIOD, PERIODS } from 'pages/sales/periods';
import { useComplaints, useComplaintStatistics } from 'queries/complaints';
import { useAllPickupPoints } from 'queries/pickup-points';

import { ComplaintRow } from './complaint-row';

const PointsTable = ({ points }: { points: PointComplaints[] }) => {
  const { t } = useTranslation();
  return (
    <table className={panelStyles.table}>
      <thead>
        <tr>
          <th scope="col">{t('managedOrders.filters.point')}</th>
          <th scope="col">{t('complaints.statistics.complaints')}</th>
          <th scope="col">{t('complaints.statistics.suggestions')}</th>
          <th scope="col">{t('complaints.statistics.open')}</th>
        </tr>
      </thead>
      <tbody>
        {points.map(({ pointId, pointName, complaints, suggestions, open }) => (
          <tr key={pointId ?? ''}>
            <th scope="row">
              {pointId ? (
                <Link to={routes.accountComplaintsOfPoint(pointId)}>{pointName}</Link>
              ) : (
                t('complaints.noPoint')
              )}
            </th>
            <td>{complaints}</td>
            <td>{suggestions}</td>
            <td>{open}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
};

const ComplaintsPage = () => {
  const { t } = useTranslation();
  const [params, setParams] = useSearchParams();
  const requested = params.get('period') ?? '';
  const period = requested in PERIODS ? requested : DEFAULT_PERIOD;
  const status = COMPLAINT_STATUSES.find((item) => item === params.get('status'));
  const point = params.get('point') ?? '';
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const statistics = useComplaintStatistics(PERIODS[period].unit, PERIODS[period].count);
  const complaints = useComplaints({ pickupPointId: point, status, pageIndex });
  const openPoints = useAllPickupPoints().data ?? [];
  usePageTitle(t('complaints.title'));

  // Los abiertos y, si ya cerraron, los que tienen alguna.
  const points = new Map(openPoints.map(({ id, name }) => [id, name]));
  statistics.data?.forEach(({ pointId, pointName }) => {
    if (pointId && pointName) points.set(pointId, pointName);
  });

  /** Cambia lo que se indique y conserva lo demás; salvo al pasar de página, vuelve a la primera. */
  const goTo = (next: { period?: string; status?: string; point?: string; page?: string }) => {
    const query = new URLSearchParams();
    Object.entries({ period: params.get('period'), status, point, ...next }).forEach(
      ([key, value]) => value && query.set(key, value),
    );
    setParams(query);
  };

  return (
    <PanelPage title={t('complaints.title')} lead={t('complaints.lead')}>
      <PanelSection
        title={t('complaints.statistics.title')}
        control={
          <SelectField
            label={t('sales.points.period')}
            value={period}
            options={Object.keys(PERIODS).map((value) => ({
              value,
              label: t(`sales.statistics.periods.${value}`),
            }))}
            onChange={({ target }) => goTo({ period: target.value })}
          />
        }
      >
        {statistics.isError && <Alert variant="error">{t('sales.statistics.error')}</Alert>}
        {statistics.data &&
          (statistics.data.length > 0 ? (
            <PointsTable points={statistics.data} />
          ) : (
            <p className={panelStyles.meta}>{t('complaints.statistics.empty')}</p>
          ))}
      </PanelSection>
      <PanelFilters>
        <SelectField
          label={t('managedOrders.filters.status')}
          placeholder={t('complaints.allStatuses')}
          value={status ?? ''}
          options={COMPLAINT_STATUSES.map((value) => ({
            value,
            label: t(`complaints.status.${value}`),
          }))}
          onChange={({ target }) => goTo({ status: target.value })}
        />
        <SelectField
          label={t('managedOrders.filters.point')}
          placeholder={t('managedOrders.filters.allPoints')}
          value={point}
          options={[...points].map(([value, label]) => ({ value, label }))}
          onChange={({ target }) => goTo({ point: target.value })}
        />
      </PanelFilters>
      {complaints.isPending && <PageLoader label={t('complaints.loading')} />}
      {complaints.isError && <Alert variant="error">{t('complaints.error')}</Alert>}
      {complaints.data?.items.length === 0 && (
        <PanelEmpty
          icon={<MessageSquare />}
          title={t(point || status ? 'complaints.notFound' : 'complaints.empty')}
          onClear={point || status ? () => goTo({ point: '', status: '' }) : undefined}
        />
      )}
      {complaints.data && complaints.data.items.length > 0 && (
        <>
          <PanelCount>{t('complaints.count', { count: complaints.data.totalCount })}</PanelCount>
          <ul className={panelStyles.list}>
            {complaints.data.items.map((complaint) => (
              <ComplaintRow key={complaint.id} complaint={complaint} />
            ))}
          </ul>
          <Pager
            pageIndex={pageIndex}
            totalPages={complaints.data.totalPages}
            onChange={(page) => goTo({ page: String(page) })}
          />
        </>
      )}
    </PanelPage>
  );
};

/** /account/complaints: quejas y sugerencias, por punto (gerencia comercial y administradores). */
export const ManagedComplaints = () => (
  <StaffOnly roles={['Administrator', 'AdministrativeDirector']}>
    <ComplaintsPage />
  </StaffOnly>
);
