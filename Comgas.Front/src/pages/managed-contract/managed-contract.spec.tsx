import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { ManagedContract } from '.';

const NUMBER = 'CG-2027-000101-7';

const contract = {
  contractNumber: NUMBER,
  status: 'Active',
  segment: 'Family',
  businessType: null as string | null,
  businessName: null as string | null,
  taxId: null as string | null,
  holderFullName: 'María Pérez García',
  nationalId: '85010112345',
  phone: '+5351234567',
  email: 'maria@example.com',
  provinceId: 'cienfuegos',
  provinceName: 'Cienfuegos',
  municipalityId: 'cruces',
  municipalityName: 'Cruces',
  address: 'Calle 1 # 23',
  languageCode: 'es',
  createdAt: '2026-12-20T15:00:00Z',
  accountEmail: null as string | null,
  heldCylindersQuantity: 1,
  ordersQuantity: 3,
  openOrdersQuantity: 1,
  changes: [] as unknown[],
  rowVersion: 5,
};

const mockApi = ({
  role = 'Manager',
  get = () => contract,
}: { role?: string; get?: () => unknown } = {}) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url.startsWith('/management/contracts/')) return { data: get() };
    if (url === '/provinces') {
      return {
        data: [
          { provinceId: 'cienfuegos', name: 'Cienfuegos', hasCoverage: true },
          { provinceId: 'habana', name: 'La Habana', hasCoverage: true },
          { provinceId: 'granma', name: 'Granma', hasCoverage: false },
        ],
      };
    }
    if (url.startsWith('/provinces/')) {
      const municipality = (municipalityId: string, name: string, hasCoverage: boolean) => ({
        municipalityId,
        name,
        hasCoverage,
        pickupPointsQuantity: hasCoverage ? 1 : 0,
      });
      return {
        data: url.includes('habana')
          ? [municipality('boyeros', 'Boyeros', true), municipality('playa', 'Playa', false)]
          : // El del contrato se ha quedado sin servicio.
            [municipality('cruces', 'Cruces', false), municipality('lajas', 'Lajas', true)],
      };
    }
    return {
      data: {
        userId: 'u-1',
        email: 'perucho@comgas.example',
        fullName: 'Perucho',
        role,
        isTwoFactorEnabled: false,
        twoFactorSetupRequired: false,
        languageCode: 'es',
        isEmailConfirmed: true,
      },
    };
  });

const renderPage = () =>
  renderWithProviders(
    <Routes>
      <Route path="/account/customers/contracts/:contractNumber" element={<ManagedContract />} />
      <Route path="*" element={<p>Otra página</p>} />
    </Routes>,
    { route: `/account/customers/contracts/${NUMBER}` },
  );

const field = (name: RegExp) => screen.getByRole('textbox', { name });

const openForm = async (user: ReturnType<typeof userEvent.setup>) => {
  await user.click(await screen.findByRole('button', { name: 'Corregir los datos' }));
  await screen.findByRole('button', { name: 'Guardar los cambios' });
};

describe('ManagedContract', () => {
  afterEach(() => vi.restoreAllMocks());

  it.each(['Manager', 'Administrator'])('%s ve los datos y los cambios', async (role) => {
    mockApi({
      role,
      get: () => ({
        ...contract,
        segment: 'Business',
        businessName: 'Hostal Sol',
        businessType: 'Hostel',
        accountEmail: 'cuenta@example.com',
        changes: [
          {
            contractChangeId: 'c-2',
            changedAt: '2026-12-22T14:00:00Z',
            authorName: 'Perucho',
            statusTo: 'Suspended',
            changedFields: [],
            note: 'Datos falsos',
          },
          {
            contractChangeId: 'c-1',
            changedAt: '2026-12-21T14:00:00Z',
            authorName: null,
            statusTo: null,
            changedFields: ['Phone', 'Address'],
            note: 'Se mudó',
          },
        ],
      }),
    });
    const { container } = renderPage();

    expect(await screen.findByRole('heading', { name: `Contrato ${NUMBER}` })).toBeInTheDocument();
    expect(screen.getByText('Hostal Sol · Hostal')).toBeInTheDocument();
    expect(screen.getByText('85010112345')).toBeInTheDocument();
    expect(screen.getByText('cuenta@example.com')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '3 pedidos (1 abierto)' })).toHaveAttribute(
      'href',
      expect.stringContaining(NUMBER),
    );
    const changes = within(screen.getByRole('region', { name: 'Cambios' }));
    expect(changes.getByText('Suspendido — Datos falsos')).toBeInTheDocument();
    expect(changes.getByText('Corregido: teléfono y dirección — Se mudó')).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('corrige los datos con una nota', async () => {
    const user = userEvent.setup();
    mockApi();
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: {} });
    const { container } = renderPage();

    await openForm(user);
    expect(await axe(container)).toHaveNoViolations();
    // Su municipio sigue elegido aunque ya no tenga servicio.
    expect(screen.getByRole('combobox', { name: /Municipio/ })).toHaveValue('cruces');
    await user.clear(field(/Teléfono/));
    await user.type(field(/Teléfono/), '+53 5 999 9999');
    await user.click(screen.getByRole('button', { name: 'Guardar los cambios' }));
    expect(await screen.findByText('Este campo es obligatorio.')).toBeInTheDocument();
    expect(put).not.toHaveBeenCalled();

    await user.selectOptions(screen.getByRole('combobox', { name: /Provincia/ }), 'habana');
    await screen.findByRole('option', { name: 'Boyeros' });
    expect(screen.queryByRole('option', { name: 'Playa' })).not.toBeInTheDocument();
    await user.selectOptions(screen.getByRole('combobox', { name: /Municipio/ }), 'boyeros');
    await user.type(field(/Motivo de la corrección/), 'Se mudó');
    await user.click(screen.getByRole('button', { name: 'Guardar los cambios' }));

    expect(await screen.findByText('Datos corregidos.')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith(`/management/contracts/${NUMBER}`, {
      businessType: null,
      businessName: null,
      taxId: null,
      holderFullName: 'María Pérez García',
      nationalId: '85010112345',
      phone: '+5359999999',
      email: 'maria@example.com',
      municipalityId: 'boyeros',
      address: 'Calle 1 # 23',
      languageCode: 'es',
      note: 'Se mudó',
      rowVersion: 5,
    });
  });

  it.each([
    [new ApiError(409), /mientras lo corregías/],
    [new ApiError(500), /No se ha podido guardar/],
  ])('avisa si no se guardan los datos (%#)', async (error, text) => {
    const user = userEvent.setup();
    mockApi();
    vi.spyOn(apiClient, 'put').mockRejectedValue(error);
    renderPage();

    await openForm(user);
    await user.type(field(/Motivo de la corrección/), 'Se mudó');
    await user.click(screen.getByRole('button', { name: 'Guardar los cambios' }));
    expect(await screen.findByText(text)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.getByRole('button', { name: 'Corregir los datos' })).toBeInTheDocument();
  });

  it('suspende y reactiva, siempre con el motivo', async () => {
    const user = userEvent.setup();
    let status = 'Active';
    mockApi({ get: () => ({ ...contract, status }) });
    const post = vi.spyOn(apiClient, 'post').mockImplementation(async (_url, body) => {
      status = (body as { targetStatus: string }).targetStatus;
      return { data: {} };
    });
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Suspender el contrato' }));
    await user.click(screen.getByRole('button', { name: 'Suspender el contrato' }));
    expect(screen.getByText('Escribe el motivo.')).toBeInTheDocument();
    expect(post).not.toHaveBeenCalled();
    await user.type(field(/Motivo/), 'Datos falsos');
    await user.click(screen.getByRole('button', { name: 'Suspender el contrato' }));

    await user.click(await screen.findByRole('button', { name: 'Reactivar el contrato' }));
    expect(post).toHaveBeenLastCalledWith(`/management/contracts/${NUMBER}/status-changes`, {
      targetStatus: 'Suspended',
      reason: 'Datos falsos',
      rowVersion: 5,
    });
    await user.type(field(/Motivo/), 'Aclarado');
    await user.click(screen.getByRole('button', { name: 'Reactivar el contrato' }));
    expect(
      await screen.findByRole('button', { name: 'Suspender el contrato' }),
    ).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith(
      `/management/contracts/${NUMBER}/status-changes`,
      expect.objectContaining({ targetStatus: 'Active', reason: 'Aclarado' }),
    );
  });

  it.each([
    [409, /Otra persona cambió este contrato antes/],
    [500, /No se ha podido guardar/],
  ])('avisa si no se suspende (%i)', async (code, text) => {
    const user = userEvent.setup();
    mockApi();
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(code));
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Suspender el contrato' }));
    await user.type(field(/Motivo/), 'Datos falsos');
    await user.click(screen.getByRole('button', { name: 'Suspender el contrato' }));
    expect(await screen.findByText(text)).toBeInTheDocument();
  });

  it('uno de baja no se puede cambiar', async () => {
    mockApi({ get: () => ({ ...contract, status: 'Terminated' }) });
    renderPage();
    expect(await screen.findByText(/está de baja y ya no se puede cambiar/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Corregir los datos' })).not.toBeInTheDocument();
  });

  it.each([
    [404, 'Este contrato no existe.'],
    [403, /No se ha podido cargar el contrato/],
  ])('avisa si no se puede abrir (%i)', async (code, text) => {
    mockApi({
      get: () => {
        throw new ApiError(code);
      },
    });
    renderPage();
    expect(await screen.findByText(text)).toBeInTheDocument();
  });

  it('un cliente no entra', async () => {
    const get = mockApi({ role: 'Customer' });
    renderPage();
    expect(await screen.findByText('Otra página')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith(`/management/contracts/${NUMBER}`);
  });
});
