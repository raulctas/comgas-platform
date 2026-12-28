import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Link, Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { Account } from 'pages/account/account';
import { useCurrentUser } from 'queries/accounts';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Signup } from './signup';

const renderSignup = (route = '/signup') =>
  renderWithProviders(
    <Routes>
      <Route path="/signup" element={<Signup />} />
      <Route path="/buy" element={<h1>Comprar</h1>} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
    </Routes>,
    { route },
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

  it('se puede vivir en Cuba, y con ?next= sigue donde estaba', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockRejectedValue(new ApiError(401));
    vi.spyOn(apiClient, 'post').mockResolvedValue({ data: {} });
    renderSignup('/signup?next=%2Fbuy%3Fproduct%3Dx');

    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveAttribute(
      'href',
      '/login?next=%2Fbuy%3Fproduct%3Dx',
    );
    await fill(user);
    await user.selectOptions(screen.getByLabelText(/País donde vives/), 'CU');
    await user.click(screen.getByRole('button', { name: 'Crear cuenta' }));

    expect(await screen.findByRole('heading', { name: 'Comprar' })).toBeInTheDocument();
  });

  it('si antes se visitó la web sin sesión, entra en Mi cuenta y no vuelve a pedir el acceso', async () => {
    const user = userEvent.setup();
    let isSignedIn = false;
    vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
      if (url !== '/accounts/me') return { data: [] };
      if (!isSignedIn) throw new ApiError(401);
      return {
        data: {
          userId: 'u-1',
          email: 'luis@correo.example',
          fullName: 'Luis Pérez',
          role: 'Customer',
          isTwoFactorEnabled: false,
          twoFactorSetupRequired: false,
          languageCode: 'es',
          isEmailConfirmed: false,
          phone: null,
          countryId: 'ES',
        },
      };
    });
    vi.spyOn(apiClient, 'post').mockImplementation(async () => {
      isSignedIn = true;
      return { data: {} };
    });
    // Como la cabecera de la web: pregunta quién hay dentro, y la página de alta no la tiene.
    const HomePage = () =>
      useCurrentUser().isSuccess ? <Link to="/signup">Ir al alta</Link> : null;
    renderWithProviders(
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/signup" element={<Signup />} />
        <Route path="/account" element={<Account />} />
        <Route path="/login" element={<h1>Acceder</h1>} />
      </Routes>,
      { route: '/' },
    );

    await user.click(await screen.findByRole('link', { name: 'Ir al alta' }));
    await fill(user);
    await user.click(screen.getByRole('button', { name: 'Crear cuenta' }));

    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Acceder' })).not.toBeInTheDocument();
  });

  it('si el correo ya tiene cuenta, lo dice y ofrece entrar', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(409, { code: 'Duplicated' }));
    renderSignup();

    await fill(user);
    await user.type(screen.getByLabelText(/Teléfono/), '+34 600 000 000');
    await user.click(screen.getByRole('button', { name: 'Crear cuenta' }));

    expect(await screen.findByText('Ya hay una cuenta con ese correo.')).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Iniciar sesión' })[0]).toHaveAttribute(
      'href',
      '/login',
    );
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
