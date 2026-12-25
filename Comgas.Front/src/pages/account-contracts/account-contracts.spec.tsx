import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { AccountContracts } from './account-contracts';

const customer = {
  userId: 'u-1',
  email: 'luis@correo.example',
  fullName: 'Luis Pérez',
  role: 'Customer',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
  isEmailConfirmed: true,
};

const contract = {
  contractNumber: 'CG-2027-000101-7',
  segment: 'Family',
  businessName: null,
  holderFullName: 'María Pérez García',
  municipalityName: 'Cruces',
  provinceName: 'Cienfuegos',
  status: 'Active',
  heldCylindersQuantity: 1,
  createdAt: '2026-12-20T15:00:00Z',
};

const mockGet = (user: object | null, contracts: object[] = []) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url === '/accounts/me') {
      if (!user) throw new ApiError(401);
      return { data: user };
    }
    return { data: contracts };
  });

const renderPage = () =>
  renderWithProviders(
    <Routes>
      <Route path="/account/contracts" element={<AccountContracts />} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
      <Route path="/login" element={<h1>Acceso</h1>} />
    </Routes>,
    { route: '/account/contracts' },
  );

describe('AccountContracts', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra los contratos de la cuenta, sin el carné', async () => {
    mockGet(customer, [
      contract,
      {
        ...contract,
        contractNumber: 'CG-2027-000102-5',
        segment: 'Business',
        businessName: 'Paladar El Sol',
        status: 'Suspended',
      },
    ]);
    const { container } = renderPage();

    expect(await screen.findByRole('heading', { name: 'María Pérez García' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Para quién compro' })).toBeInTheDocument();
    expect(screen.getAllByText('Cruces, Cienfuegos', { exact: false })).toHaveLength(2);
    expect(screen.getByText('Activo')).toBeInTheDocument();
    expect(screen.getByText('Suspendido')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Paladar El Sol' })).toBeInTheDocument();
    expect(screen.getAllByText('María Pérez García')).toHaveLength(2);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('si no ha comprado para nadie, invita a comprar', async () => {
    mockGet(customer);
    renderPage();

    expect(await screen.findByText(/Todavía no has comprado para nadie/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Hacer un pedido' })).toHaveAttribute('href', '/buy');
  });

  it('añade un contrato existente con su número y el carné del titular', async () => {
    const user = userEvent.setup();
    mockGet(customer);
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: contract });
    renderPage();

    await user.type(await screen.findByLabelText(/Número de contrato/), ' cg-2027-000101-7 ');
    await user.type(screen.getByLabelText(/Carné de identidad del titular/), '85010112345');
    await user.click(screen.getByRole('button', { name: 'Añadir el contrato' }));

    expect(
      await screen.findByText('El contrato CG-2027-000101-7 ya está en tu cuenta.'),
    ).toBeInTheDocument();
    expect(screen.getByLabelText(/Número de contrato/)).toHaveValue('');
    expect(post).toHaveBeenCalledWith('/accounts/me/contracts', {
      contractNumber: 'CG-2027-000101-7',
      nationalId: '85010112345',
    });
  });

  it.each([
    ['ContractNotLinkable', 400, 'El número de contrato o el carné del titular no son correctos.'],
    ['ContractAlreadyLinked', 409, 'Ese contrato ya está en otra cuenta.'],
    [undefined, 500, 'Algo ha fallado. Inténtalo de nuevo.'],
  ])('explica el error %s', async (code, status, text) => {
    const user = userEvent.setup();
    mockGet(customer);
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(status, { code: code as never }));
    renderPage();

    await user.type(await screen.findByLabelText(/Número de contrato/), 'CG-2027-000101-7');
    await user.type(screen.getByLabelText(/Carné de identidad del titular/), '85010112345');
    await user.click(screen.getByRole('button', { name: 'Añadir el contrato' }));

    expect(await screen.findByText(text, { exact: false })).toBeInTheDocument();
  });

  it('si no se pueden cargar, lo dice', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/accounts/me') return { data: customer };
      throw new ApiError(500);
    });
    renderPage();

    expect(
      await screen.findByText('No hemos podido cargar para quién compras'),
    ).toBeInTheDocument();
  });

  it('sin sesión lleva al acceso, y un gestor va a Mi cuenta', async () => {
    const get = mockGet(null);
    const { unmount } = renderPage();
    expect(await screen.findByRole('heading', { name: 'Acceso' })).toBeInTheDocument();
    unmount();

    get.mockRestore();
    mockGet({ ...customer, role: 'Manager' });
    renderPage();
    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
  });
});
