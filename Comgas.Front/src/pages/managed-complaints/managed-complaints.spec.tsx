import { fireEvent, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { ManagedComplaints } from '.';

const complaint = {
  complaintId: 'c-1',
  trackingCode: 'K7M2P9QX',
  type: 'Complaint',
  status: 'Open',
  pickupPointName: 'COMGAS Cruces' as string | null,
  reservationCode: 'X5J8JFWYF8' as string | null,
  hasOrder: true,
  message: 'Venía sin tapón.',
  senderName: 'Ana',
  senderEmail: 'ana@example.com',
  createdAt: '2026-12-22T14:00:00Z',
};
const suggestion = {
  ...complaint,
  complaintId: 'c-2',
  trackingCode: 'AB2CD3EF',
  type: 'Suggestion',
  status: 'Answered',
  pickupPointName: null,
  reservationCode: null,
  answeredAt: '2026-12-23T14:00:00Z',
  answeredByName: 'Ismelys',
};
const statistics = [
  {
    pickupPointId: 'pp-cerrado',
    pickupPointName: 'COMGAS Cruces',
    complaintsQuantity: 4,
    suggestionsQuantity: 0,
    openQuantity: 3,
  },
  { complaintsQuantity: 0, suggestionsQuantity: 1, openQuantity: 0 },
];

const mockApi = (items: () => unknown[], points: () => unknown[] = () => statistics) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url === '/accounts/me') return { data: { userId: 'u-1', role: 'AdministrativeDirector' } };
    if (url === '/management/orders/pickup-points') {
      return { data: [{ pickupPointId: 'pp-2', name: 'COMGAS Trinidad' }] };
    }
    if (url.endsWith('/statistics')) return { data: points() };
    const list = items();
    return { data: { items: list, pageIndex: 0, totalCount: list.length, totalPages: 2 } };
  });

const renderAt = (route = '/account/complaints') =>
  renderWithProviders(
    <Routes>
      <Route path="/account/complaints" element={<ManagedComplaints />} />
    </Routes>,
    { route },
  );

const listCalls = () =>
  vi
    .mocked(apiClient.get)
    .mock.calls.filter(([url]) => url === '/management/complaints')
    .map(([, config]) => config?.params as unknown);

describe('ManagedComplaints', () => {
  afterEach(() => vi.restoreAllMocks());

  it('cuenta las de cada punto y enseña cada una, con cómo responderla', async () => {
    mockApi(() => [
      complaint,
      suggestion,
      { ...complaint, complaintId: 'c-3', trackingCode: 'ZZ2ZZ3ZZ', hasOrder: false },
      { ...suggestion, complaintId: 'c-4', trackingCode: 'QQ2QQ3QQ', type: 'Contact' },
    ]);
    const { container } = renderAt();

    const cells = async (name: RegExp) =>
      within(await screen.findByRole('row', { name }))
        .getAllByRole('cell')
        .map((cell) => cell.textContent);
    expect(await cells(/COMGAS Cruces/)).toEqual(['4', '0', '3']);
    expect(await cells(/No es sobre un punto/)).toEqual(['0', '1', '0']);

    const [first, second, third, question] = (
      await screen.findAllByRole('heading', { level: 2, name: /^(Queja|Sugerencia|Consulta) / })
    ).map((title) => within(title.closest('li')!));
    expect(first.getByText('Venía sin tapón.')).toBeInTheDocument();
    expect(first.getByRole('link', { name: 'X5J8JFWYF8' })).toHaveAttribute(
      'href',
      '/account/orders/X5J8JFWYF8',
    );
    expect(first.getByRole('link', { name: 'Responder por correo' })).toHaveAttribute(
      'href',
      'mailto:ana@example.com?subject=Tu%20mensaje%20a%20Energy%20Comgas%20(K7M2P9QX)',
    );
    expect(second.getByText(/Respondido el .*2026.* · Ismelys/)).toBeInTheDocument();
    expect(second.queryByRole('link', { name: 'Responder por correo' })).toBeNull();
    // En una consulta no se pregunta el punto: no se dice que falta.
    expect(second.getByText(/No es sobre un punto · /)).toBeInTheDocument();
    expect(question.queryByText(/No es sobre un punto/)).not.toBeInTheDocument();
    expect(third.getByText(/X5J8JFWYF8 \(no existe\)/)).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('se marca como respondida y se puede volver atrás; si falla, lo dice', async () => {
    const user = userEvent.setup();
    let status = 'Open';
    mockApi(() => [{ ...complaint, status }]);
    const put = vi.spyOn(apiClient, 'put').mockImplementation(async (_, body) => {
      status = (body as { status: string }).status;
      return {};
    });
    renderAt();

    await user.click(await screen.findByRole('button', { name: 'Marcar como respondido' }));
    expect(put).toHaveBeenLastCalledWith('/management/complaints/c-1/status', {
      status: 'Answered',
    });
    put.mockRejectedValueOnce(new ApiError(500));
    await user.click(await screen.findByRole('button', { name: 'Marcar como sin responder' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(/No hemos podido cambiar/);
  });

  it('se filtra por punto, tipo, estado y fechas, y pasa de página', async () => {
    const user = userEvent.setup();
    mockApi(() => [complaint]);
    renderAt('/account/complaints?from=nada');

    await screen.findByRole('row', { name: /COMGAS Cruces/ });
    expect(listCalls()[0]).toMatchObject({ from: undefined, to: undefined });
    fireEvent.change(screen.getByLabelText('Fecha de inicio'), { target: { value: '2026-01-15' } });
    fireEvent.change(screen.getByLabelText('Fecha de fin'), { target: { value: '2026-02-20' } });
    await user.click(await screen.findByRole('link', { name: 'COMGAS Cruces' }));
    expect(await screen.findByRole('option', { name: 'COMGAS Trinidad' })).toBeInTheDocument();
    expect(screen.getByLabelText('Punto de entrega')).toHaveValue('pp-cerrado');
    await user.selectOptions(screen.getByLabelText('Tipo'), 'Consulta');
    await user.selectOptions(screen.getByLabelText('Estado'), 'Sin responder');
    await user.click(await screen.findByRole('button', { name: 'Siguiente' }));

    expect(listCalls().at(-1)).toEqual({
      pickupPointId: 'pp-cerrado',
      type: 'Contact',
      status: 'Open',
      pageIndex: 1,
      from: '2026-01-15',
      to: '2026-02-20',
    });
    expect(apiClient.get).toHaveBeenCalledWith('/management/complaints/statistics', {
      params: { from: '2026-01-15', to: '2026-02-20' },
    });
    await user.selectOptions(screen.getByLabelText('Punto de entrega'), 'Todos los puntos');
    expect(listCalls().at(-1)).toMatchObject({ pickupPointId: undefined, pageIndex: 0 });
  });

  it('dice si no hay ninguna, y si no se pueden cargar', async () => {
    const user = userEvent.setup();
    mockApi(
      () => [],
      () => [],
    );
    const { unmount } = renderAt('/account/complaints?status=Open&from=2026-01-15');
    expect(await screen.findByText('No hay ningún mensaje con esos filtros.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Quitar los filtros' }));
    expect(screen.getByLabelText('Fecha de inicio')).toHaveValue('');
    expect(await screen.findByText('Todavía no hay mensajes.')).toBeInTheDocument();
    expect(screen.getByText('No ha habido ninguna en este periodo.')).toBeInTheDocument();
    unmount();

    const fail = () => {
      throw new ApiError(500);
    };
    mockApi(fail, fail);
    renderAt();
    expect(await screen.findByText(/No hemos podido cargar los mensajes/)).toBeInTheDocument();
    expect(await screen.findByText(/No hemos podido cargar las estadísticas/)).toBeInTheDocument();
  });
});
