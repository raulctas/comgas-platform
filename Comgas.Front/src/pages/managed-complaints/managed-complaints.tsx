import { MessageSquare } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { DateRangeFields } from 'components/date-range-fields';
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
import { useDateRange } from 'hooks/use-date-range';
import { usePageTitle } from 'hooks/use-page-title';
import { COMPLAINT_STATUSES, type PointComplaints } from 'interfaces/complaints';
import type { DateRange } from 'libs/date-range';
import { StaffOnly } from 'pages/managed-orders';
import { useComplaints, useComplaintStatistics } from 'queries/complaints';
import { useOrderPickupPoints } from 'queries/managed-orders';

import { ComplaintRow } from './complaint-row';

const PointsTable = ({
  points,
  linkTo,
}: {
  points: PointComplaints[];
  linkTo: (pointId: string) => string;
}) => {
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
              {pointId ? <Link to={linkTo(pointId)}>{pointName}</Link> : t('complaints.noPoint')}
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
  const range = useDateRange({ from: '', to: '' });
  const status = COMPLAINT_STATUSES.find((item) => item === params.get('status'));
  const point = params.get('point') ?? '';
  const pageIndex = Math.max(0, Number.parseInt(params.get('page') ?? '0', 10) || 0);
  const statistics = useComplaintStatistics(range);
  const complaints = useComplaints({ ...range, pickupPointId: point, status, pageIndex });
  const allPoints = useOrderPickupPoints().data ?? [];
  const isFiltered = Boolean(point || status || range.from || range.to);
  usePageTitle(t('complaints.title'));

  // Todos y, si ya se eliminaron, los que tienen alguna.
  const points = new Map(allPoints.map(({ pickupPointId, name }) => [pickupPointId, name]));
  statistics.data?.forEach(({ pointId, pointName }) => {
    if (pointId && pointName) points.set(pointId, pointName);
  });

  /** Cambia lo que se indique y conserva lo demás; salvo al pasar de página, vuelve a la primera. */
  const queryWith = (
    next: Partial<DateRange> & { status?: string; point?: string; page?: string },
  ) => {
    const query = new URLSearchParams();
    Object.entries({ ...range, status, point, ...next }).forEach(
      ([key, value]) => value && query.set(key, value),
    );
    return query;
  };
  const goTo = (next: Parameters<typeof queryWith>[0]) => setParams(queryWith(next));

  return (
    <PanelPage title={t('complaints.title')} lead={t('complaints.lead')}>
      {/* Las fechas, arriba: valen para la tabla y para la lista. */}
      <PanelFilters>
        <DateRangeFields isOptional value={range} onChange={goTo} />
      </PanelFilters>
      <PanelSection title={t('complaints.statistics.title')}>
        {statistics.isError && <Alert variant="error">{t('sales.statistics.error')}</Alert>}
        {statistics.data &&
          (statistics.data.length > 0 ? (
            <PointsTable
              points={statistics.data}
              linkTo={(pointId) => `?${queryWith({ status: '', point: pointId })}`}
            />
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
          title={t(isFiltered ? 'complaints.notFound' : 'complaints.empty')}
          onClear={isFiltered ? () => goTo({ from: '', to: '', point: '', status: '' }) : undefined}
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
