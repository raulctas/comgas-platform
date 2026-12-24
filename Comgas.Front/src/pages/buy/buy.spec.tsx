import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { DEMO_CUSTOMER_CONTRACTS } from 'data/demo-customer';
import { DEMO_ORDER } from 'data/demo-orders';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import type { Schemas } from 'libs/api/schemas';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Buy } from './buy-page';

type User = ReturnType<typeof userEvent.setup>;

/** Monta la compra y espera a que llegue el flujo, que se carga bajo demanda. */
const renderBuy = async (route = '/buy', language = 'es', waitForContracts = true) => {
  const result = renderWithProviders(
    <Routes>
      <Route path="/buy" element={<Buy />} />
    </Routes>,
    { route, language },
  );
  // La primera vez se carga el flujo entero: con la máquina ocupada tarda más de un segundo.
  await screen.findByRole(
    'region',
    { name: language === 'es' ? /Contrato/ : /Contract/ },
    { timeout: 5000 },
  );
  if (waitForContracts) {
    await screen.findByRole('radio', { name: /CG-2027-000101-7/ });
  }
  return result;
};

const step = (name: RegExp | string) => screen.getByRole('region', { name });

const useContract = async (user: User, contractNumber: string) => {
  await user.click(screen.getByRole('radio', { name: new RegExp(contractNumber) }));
  await user.click(await screen.findByRole('button', { name: 'Sí, continuar' }));
};

/** La cuenta tiene solo estos contratos; lo demás, como siempre. */
const withContracts = (contracts: typeof DEMO_CUSTOMER_CONTRACTS) => {
  const get = apiClient.get.bind(apiClient);
  vi.spyOn(apiClient, 'get').mockImplementation(((url: string, config?: object) =>
    url === '/accounts/me/contracts'
      ? Promise.resolve({ data: contracts })
      : get(url, config)) as typeof apiClient.get);
};

/** El pedido de ejemplo, con otros datos. */
const withOrder = (order: typeof DEMO_ORDER) => {
  const get = apiClient.get.bind(apiClient);
  vi.spyOn(apiClient, 'get').mockImplementation(((url: string, config?: object) =>
    url.startsWith('/orders/')
      ? Promise.resolve({ data: order })
      : get(url, config)) as typeof apiClient.get);
};

const contract = (number: string) =>
  DEMO_CUSTOMER_CONTRACTS.find(({ contractNumber }) => contractNumber === number)!;

describe('Buy', () => {
  afterEach(() => vi.restoreAllMocks());

  it('con un solo contrato que puede comprar empieza en los servicios, y se puede cambiar', async () => {
    const user = userEvent.setup();
    withContracts([contract('CG-2027-000102-5'), contract('CG-2027-000104-1')]);
    await renderBuy('/buy?product=recarga-10kg', 'es', false);

    await waitFor(() =>
      expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('1'),
    );
    expect(step(/Qué necesitas/)).toHaveAttribute('aria-current', 'step');
    expect(within(step(/Contrato/)).getByText('CG-2027-000102-5')).toBeInTheDocument();

    await user.click(within(step(/Contrato/)).getByRole('button', { name: /Cambiar/ }));
    expect(screen.getAllByRole('radio')).toHaveLength(2);
  });

  it('repite un pedido: mismo contrato, servicios y punto, sin lo que hubiera a medias', async () => {
    const user = userEvent.setup();
    sessionStorage.setItem(
      'comgas.purchase',
      JSON.stringify({ contractNumber: 'CG-2027-000103-3', lines: { x: 3 } }),
    );
    await renderBuy(`/buy?repeat=${DEMO_ORDER.reservationCode}`, 'es', false);

    await waitFor(() =>
      expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('2'),
    );
    expect(within(step(/Contrato/)).getByText('CG-2027-000102-5')).toBeInTheDocument();
    expect(screen.queryByText(/No todo lo de aquel pedido/)).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked();
  });

  it('al repetir pone solo lo que el contrato puede comprar ahora, y lo dice', async () => {
    withOrder({
      ...DEMO_ORDER,
      pickupPoint: null as never,
      lines: [
        { ...DEMO_ORDER.lines[0], itemsQuantity: 5 },
        { ...DEMO_ORDER.lines[0], slug: 'cilindro-nuevo-10kg', itemsQuantity: 1 },
        { ...DEMO_ORDER.lines[0], slug: 'retirado', itemsQuantity: 1 },
      ],
    });
    await renderBuy(`/buy?repeat=${DEMO_ORDER.reservationCode}`, 'es', false);

    expect(await screen.findByText(/No todo lo de aquel pedido/)).toBeInTheDocument();
    expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('2');
    expect(screen.getByRole('group', { name: 'Cilindro nuevo con gas' })).toHaveTextContent('0');
  });

  it('si el contrato del pedido ya no puede comprar, se elige otro y se empieza de cero', async () => {
    const user = userEvent.setup();
    withOrder({
      ...DEMO_ORDER,
      contract: { ...DEMO_ORDER.contract, contractNumber: 'CG-2027-000104-1' },
    });
    await renderBuy(`/buy?repeat=${DEMO_ORDER.reservationCode}`);

    expect(step(/Contrato/)).toHaveAttribute('aria-current', 'step');
    await useContract(user, 'CG-2027-000102-5');
    expect(await screen.findByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('0');
  });

  it('si el pedido que se repite no es de la cuenta, se compra desde cero', async () => {
    await renderBuy('/buy?repeat=ZZZZZZZZZZ');

    expect(step(/Contrato/)).toHaveAttribute('aria-current', 'step');
  });

  it('un único contrato suspendido explica por qué no se puede comprar', async () => {
    withContracts([contract('CG-2027-000104-1')]);
    await renderBuy('/buy', 'es', false);

    expect(await screen.findByText('Este contrato no está activo')).toBeInTheDocument();
    expect(step(/Contrato/)).toHaveAttribute('aria-current', 'step');
  });

  it('sin contratos lleva a contratar sin perder el servicio elegido', async () => {
    withContracts([]);
    await renderBuy('/buy?product=recarga-10kg', 'es', false);

    expect(await screen.findByText('Aún no tienes contratos en tu cuenta')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Contratar/ })).toHaveAttribute(
      'href',
      '/contract?product=recarga-10kg',
    );
  });

  it('el contrato recién creado viene elegido, y lo guardado de otro no vale', async () => {
    sessionStorage.setItem(
      'comgas.purchase',
      JSON.stringify({ contractNumber: 'CG-2027-000103-3', lines: { x: 3 } }),
    );
    await renderBuy('/buy?contract=CG-2027-000101-7', 'es', false);

    expect(await screen.findByText('CG-2027-000101-7')).toBeInTheDocument();
    expect(step(/Qué necesitas/)).toHaveAttribute('aria-current', 'step');
    expect(JSON.parse(sessionStorage.getItem('comgas.purchase')!)).toMatchObject({
      contractNumber: 'CG-2027-000101-7',
      lines: {},
    });
  });

  beforeEach(() => signInMockCustomer());

  it('sin sesión pide entrar o crear una cuenta, y vuelve a la compra', async () => {
    sessionStorage.clear();
    renderWithProviders(
      <Routes>
        <Route path="/buy" element={<Buy />} />
      </Routes>,
      { route: '/buy?product=recarga-10kg' },
    );

    expect(
      await screen.findByText('Crea tu cuenta o inicia sesión para comprar'),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveAttribute(
      'href',
      '/login?next=%2Fbuy%3Fproduct%3Drecarga-10kg',
    );
    expect(screen.getByRole('link', { name: 'Crear una cuenta' })).toHaveAttribute(
      'href',
      '/signup?next=%2Fbuy%3Fproduct%3Drecarga-10kg',
    );
  });

  it('muestra los cuatro pasos, con el primero abierto, y la caja de resumen', async () => {
    await renderBuy();

    expect(screen.getByRole('heading', { level: 1, name: 'Comprar gas' })).toBeInTheDocument();
    expect(step(/Contrato/)).toHaveAttribute('aria-current', 'step');
    expect(step(/Quién paga/)).not.toHaveAttribute('aria-current');
    expect(screen.getByRole('complementary', { name: 'Resumen' })).toHaveTextContent(
      'Todavía no has elegido',
    );
  });

  it('solo ofrece los contratos de la cuenta y avisa de los suspendidos', async () => {
    const user = userEvent.setup();
    await renderBuy();

    expect(screen.getAllByRole('radio')).toHaveLength(4);
    expect(screen.getByRole('radio', { name: /Hostal La Ceiba/ })).toBeInTheDocument();
    expect(screen.queryByRole('textbox', { name: /Número de contrato/ })).not.toBeInTheDocument();

    await user.click(screen.getByRole('radio', { name: /CG-2027-000103-3/ }));
    expect(await screen.findByText('Negocio · 3 cilindros propios')).toBeInTheDocument();

    await user.click(screen.getByRole('radio', { name: /CG-2027-000104-1/ }));
    expect(await screen.findByText('Este contrato no está activo')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Sí, continuar' })).not.toBeInTheDocument();
  });

  it('sin cilindros: no deja recargar y limita los cilindros nuevos a dos', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await useContract(user, 'CG-2027-000101-7');

    const services = within(step(/Qué necesitas/));
    expect(
      services.getByText('Tu contrato aún no tiene cilindros: compra primero un cilindro nuevo.'),
    ).toBeInTheDocument();
    expect(services.getByRole('button', { name: 'Añadir uno de Recarga de 10 kg' })).toBeDisabled();
    const add = services.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' });
    await user.click(add);
    await user.click(add);
    expect(add).toBeDisabled();
    expect(screen.getByRole('complementary', { name: 'Resumen' })).toHaveTextContent(
      /Cilindro nuevo con gas × 2\s*210\sUS\$/,
    );
  });

  it('con 2 cilindros: no deja comprar cilindros nuevos y avisa de llevar el vacío en la recarga', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await useContract(user, 'CG-2027-000102-5');

    const services = within(step(/Qué necesitas/));
    expect(
      services.getByText('Ya tienes el máximo de cilindros de tu contrato (2).'),
    ).toBeInTheDocument();
    expect(
      services.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }),
    ).toBeDisabled();
    await user.click(services.getByRole('button', { name: 'Añadir uno de Recarga de 10 kg' }));
    expect(
      services.getByText(/El titular debe llevar al punto uno de sus cilindros/),
    ).toBeInTheDocument();
  });

  it('pide al menos un servicio para continuar', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await useContract(user, 'CG-2027-000103-3');

    await user.click(within(step(/Qué necesitas/)).getByRole('button', { name: 'Continuar' }));

    expect(screen.getByRole('alert')).toHaveTextContent(
      'Elige al menos un servicio para continuar.',
    );
  });

  it('solo deja elegir los puntos que ofrecen todo lo elegido y llega al pago', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await useContract(user, 'CG-2027-000101-7');

    const services = within(step(/Qué necesitas/));
    await user.click(
      services.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }),
    );
    await user.click(services.getByRole('button', { name: 'Añadir uno de Módulo de instalación' }));
    await user.click(services.getByRole('button', { name: 'Continuar' }));

    const pickup = within(step(/Dónde lo recoges/));
    const cruces = await pickup.findByRole('radio', { name: /COMGAS Cruces/ });
    await waitFor(() => expect(cruces).toBeChecked());
    expect(pickup.getByText('Sugerido')).toBeInTheDocument();
    expect(pickup.getByRole('radio', { name: /COMGAS Mal Tiempo/ })).toBeDisabled();
    expect(pickup.getByText('No ofrece: Módulo de instalación')).toBeInTheDocument();
    await user.click(pickup.getByRole('button', { name: 'Continuar' }));

    const payer = within(step(/Quién paga/));
    const pay = payer.getByRole('button', { name: /Pagar 125\sUS\$/ });
    expect(pay).toBeEnabled();
    expect(screen.getByRole('complementary', { name: 'Resumen' })).toHaveTextContent(
      'Recoges en COMGAS Cruces',
    );
    expect(within(step(/Contrato/)).getByText('CG-2027-000101-7')).toBeInTheDocument();
  });

  it('sin el módulo, los dos puntos de Cruces se pueden elegir y se puede ver toda la provincia', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await useContract(user, 'CG-2027-000101-7');
    await user.click(screen.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }));
    await user.click(within(step(/Qué necesitas/)).getByRole('button', { name: 'Continuar' }));

    const pickup = within(step(/Dónde lo recoges/));
    expect(await pickup.findByRole('radio', { name: /COMGAS Mal Tiempo/ })).toBeEnabled();
    await user.click(
      pickup.getByRole('button', { name: 'Ver los puntos de toda la provincia de Cienfuegos' }),
    );
    expect(await pickup.findByRole('radio', { name: /COMGAS Abreus/ })).toBeInTheDocument();
  });

  /** Elige una recarga y llega a los datos de pago. */
  const goToPay = async (user: User) => {
    await renderBuy();
    await user.click(screen.getByRole('radio', { name: /CG-2027-000102-5/ }));
    await user.click(await screen.findByRole('button', { name: 'Sí, continuar' }));
    await user.click(screen.getByRole('button', { name: 'Añadir uno de Recarga de 10 kg' }));
    await user.click(within(step(/Qué necesitas/)).getByRole('button', { name: 'Continuar' }));
    const pickup = within(step(/Dónde lo recoges/));
    await waitFor(() => expect(pickup.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked());
    await user.click(pickup.getByRole('button', { name: 'Continuar' }));
    return within(step(/Quién paga/));
  };

  it('Pagar crea el pedido una sola vez y lleva a la pasarela', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    const payer = await goToPay(user);
    const pay = payer.getByRole('button', { name: /Pagar 39/ });

    // Sin aceptar las condiciones no se envía nada.
    await user.click(pay);
    expect(post).not.toHaveBeenCalled();
    await user.click(payer.getByRole('checkbox', { name: /condiciones de venta/ }));

    // Falla la red: se repite con la misma clave, y con otra si cambia algo.
    post.mockRejectedValueOnce(new Error('red'));
    await user.click(pay);
    expect(await payer.findByText('No hemos podido hacer el pedido')).toBeInTheDocument();
    expect(payer.getByText(/No se ha cobrado nada/)).toBeInTheDocument();
    post.mockRejectedValueOnce(new ApiError(400, { code: 'PickupPointNotActive' }));
    await user.click(pay);
    expect(await payer.findByText(/ya no está disponible/)).toBeInTheDocument();
    await user.click(payer.getByRole('radio', { name: /Otra persona/ }));
    await user.type(payer.getByRole('textbox', { name: /Nombre.*de quien recoge/ }), 'Pedro Gómez');
    await user.type(payer.getByRole('textbox', { name: /Carné/ }), '90010154321');
    await user.click(pay);

    await waitFor(() =>
      expect(post).toHaveBeenLastCalledWith(expect.stringMatching(/^\/orders\/\w+\/payments$/)),
    );
    const sent = post.mock.calls
      .filter(([url]) => url === '/orders')
      .map(([, body]) => body as Schemas['PlaceOrderCommand']);
    expect(sent).toHaveLength(3);
    expect(sent[1].idempotencyKey).toBe(sent[0].idempotencyKey);
    expect(sent[2].idempotencyKey).not.toBe(sent[0].idempotencyKey);
    expect(sent[0].pickup).toBeNull();
    expect(sent[2]).toMatchObject({
      contractNumber: 'CG-2027-000102-5',
      pickup: { fullName: 'Pedro Gómez', nationalId: '90010154321' },
      payer: { fullName: 'Lucía Rodríguez', countryId: 'ES' },
      languageCode: 'es',
      acceptsTerms: true,
    });
    await waitFor(() => expect(sessionStorage.getItem('comgas.purchase')).toBeNull());
  });

  it('donde no hay pasarela, Pagar sigue desactivado', async () => {
    const get = apiClient.get.bind(apiClient);
    vi.spyOn(apiClient, 'get').mockImplementation((async (url: string, config?: object) => {
      const response = await get<object>(url, config);
      return url.endsWith('/purchase-options')
        ? { ...response, data: { ...response.data, isPaymentAvailable: false } }
        : response;
    }) as typeof apiClient.get);
    const payer = await goToPay(userEvent.setup());

    const pay = payer.getByRole('button', { name: /Pagar 39/ });
    expect(pay).toBeDisabled();
    expect(pay).toHaveAccessibleDescription('El pago en línea estará disponible próximamente');
  });

  it('el pagador se valida al salir de cada campo', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await useContract(user, 'CG-2027-000102-5');
    await user.click(screen.getByRole('button', { name: 'Añadir uno de Recarga de 10 kg' }));
    await user.click(within(step(/Qué necesitas/)).getByRole('button', { name: 'Continuar' }));
    const pickup = within(step(/Dónde lo recoges/));
    await waitFor(() => expect(pickup.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked());
    await user.click(pickup.getByRole('button', { name: 'Continuar' }));

    const payer = within(step(/Quién paga/));
    // Los datos de la cuenta ya vienen puestos.
    expect(payer.getByRole('combobox', { name: /País/ })).toHaveValue('ES');
    expect(payer.getByRole('textbox', { name: /Teléfono/ })).toHaveValue('+34 600 000 000');
    await user.type(payer.getByRole('textbox', { name: /Correo/ }), 'no-es-correo');
    await user.tab();

    expect(
      await payer.findByText('Escribe un correo válido, por ejemplo nombre@correo.com.'),
    ).toBeInTheDocument();
    expect(payer.getByRole('combobox', { name: /País/ })).toHaveTextContent('España');
    expect(payer.getByDisplayValue('Lucía Rodríguez')).toBeInTheDocument();

    expect(payer.getByRole('radio', { name: /El titular del contrato/ })).toBeChecked();
    await user.click(payer.getByRole('radio', { name: /Otra persona/ }));
    const carne = payer.getByRole('textbox', { name: /Carné de identidad de quien recoge/ });
    await user.type(carne, '123');
    await user.tab();
    await waitFor(() => expect(carne).toHaveAttribute('aria-invalid', 'true'));
  });

  it('desde la ficha de un servicio llega marcado, si el contrato puede comprarlo', async () => {
    const user = userEvent.setup();
    await renderBuy('/buy?product=recarga-10kg');
    await useContract(user, 'CG-2027-000102-5');

    await waitFor(() =>
      expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('1'),
    );
  });

  it('la compra en curso sobrevive a una recarga, sin datos del pagador', async () => {
    const user = userEvent.setup();
    const { unmount } = await renderBuy();
    await useContract(user, 'CG-2027-000103-3');
    await user.click(screen.getByRole('button', { name: 'Añadir uno de Módulo de instalación' }));

    const stored = JSON.parse(sessionStorage.getItem('comgas.purchase')!);
    expect(stored).toMatchObject({ contractNumber: 'CG-2027-000103-3' });
    unmount();

    await renderBuy('/buy', 'es', false);
    expect(await screen.findByRole('group', { name: 'Módulo de instalación' })).toHaveTextContent(
      '1',
    );
    expect(step(/Qué necesitas/)).toHaveAttribute('aria-current', 'step');
  });

  it('se traduce al inglés', async () => {
    const user = userEvent.setup();
    await renderBuy('/buy', 'en');

    expect(screen.getByRole('heading', { level: 1, name: 'Buy gas' })).toBeInTheDocument();
    await user.click(screen.getByRole('radio', { name: /CG-2027-000104-1/ }));
    expect(await screen.findByText('This contract is not active')).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad en el paso de servicios', async () => {
    const user = userEvent.setup();
    const { container } = await renderBuy();
    await useContract(user, 'CG-2027-000102-5');

    expect(await axe(container)).toHaveNoViolations();
  });
});
