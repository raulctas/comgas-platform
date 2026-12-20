import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Signup } from './signup';

const renderSignup = () =>
  renderWithProviders(
    <Routes>
      <Route path="/signup" element={<Signup />} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
    </Routes>,
    { route: '/signup' },
  );

const fill = async (user: ReturnType<typeof userEvent.setup>) => {
  await user.type(screen.getByLabelText(/Nombre y apellidos/), ' Luis Pérez ');
  await user.type(screen.getByLabelText(/Correo electrónico/), ' luis@correo.example ');
  await user.type(screen.getByLabelText(/^Contraseña/), 'una contraseña larga');
  await user.selectOptions(screen.getByLabelText(/País donde vives/), 'ES');
  await user.click(screen.getByRole('checkbox', { name: /condiciones del servicio/ }));
};

describe('Signup', () => {
  afterEach(() => vi.restoreAllMocks());

  it('crea la cuenta con el idioma de la web y lleva a Mi cuenta', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockRejectedValue(new ApiError(401));
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: {} });
    const { container } = renderSignup();

    expect(screen.getByRole('heading', { name: 'Crear cuenta' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'condiciones del servicio' })).toHaveAttribute(
      'href',
      '/terms',
    );
    expect(screen.getByRole('link', { name: 'política de privacidad' })).toHaveAttribute(
      'href',
      '/privacy',
    );
    expect(await axe(container)).toHaveNoViolations();
    await fill(user);
    await user.click(screen.getByRole('button', { name: 'Crear cuenta' }));

    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/accounts', {
      fullName: 'Luis Pérez',
      email: 'luis@correo.example',
      password: 'una contraseña larga',
      phone: null,
      countryId: 'ES',
      languageCode: 'es',
      acceptsTerms: true,
    });
  });

  it('si el correo ya tiene cuenta, lo dice y ofrece entrar', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(409, { code: 'Duplicated' }));
    renderSignup();

    await fill(user);
    await user.type(screen.getByLabelText(/Teléfono/), '+34 600 000 000');
    await user.click(screen.getByRole('button', { name: 'Crear cuenta' }));

    expect(await screen.findByText('Ya hay una cuenta con ese correo.')).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Entrar' })[0]).toHaveAttribute('href', '/login');
  });

  it('otro error se explica sin detalles', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(500));
    renderSignup();

    await fill(user);
    await user.click(screen.getByRole('button', { name: 'Crear cuenta' }));

    expect(await screen.findByText('Algo ha fallado. Inténtalo de nuevo.')).toBeInTheDocument();
  });
});
