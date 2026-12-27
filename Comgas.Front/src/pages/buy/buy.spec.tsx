import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { DEMO_CONTACTS } from 'data/demo-customer';
import { DEMO_ORDER } from 'data/demo-orders';
import { PRODUCTS } from 'data/products';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import type { Schemas } from 'libs/api/schemas';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Buy } from './buy-page';

type User = ReturnType<typeof userEvent.setup>;

const mount = (route = '/buy', language = 'es') =>
  renderWithProviders(
    <Routes>
      <Route path="/buy" element={<Buy />} />
    </Routes>,
    { route, language },
  );

/** Monta la compra y espera al flujo, que se carga bajo demanda: con la máquina ocupada tarda más de un segundo. */
const renderBuy = async (route = '/buy', language = 'es') => {
  const result = mount(route, language);
  await screen.findByRole(
    'region',
    { name: language === 'es' ? /Qué necesitas/ : /What do you need/ },
    { timeout: 5000 },
  );
  return result;
};

const step = (name: RegExp) => screen.getByRole('region', { name });
const WHAT = /Qué necesitas/;
const WHERE = /Dónde y quién/;
const chosen = new RegExp(DEMO_CONTACTS[1].fullName);
const other = new RegExp(DEMO_CONTACTS[0].fullName);
const PAY = /Paso 3 de 3/;
const isOpen = (name: RegExp) => expect(step(name)).toHaveAttribute('aria-current', 'step');

/** La API responde esto a las rutas que empiezan así; lo demás, como siempre. */
const answer = (prefix: string, reply: (data: never) => unknown) => {
  const get = apiClient.get.bind(apiClient);
  vi.spyOn(apiClient, 'get').mockImplementation((async (url: string, config?: object) => {
    const response = await get<never>(url, config);
    return url.startsWith(prefix) ? { ...response, data: reply(response.data) } : response;
  }) as typeof apiClient.get);
};
type Options = Schemas['PurchaseOptionsDto'];
const withOptions = (changes: Partial<Options>) =>
  answer('/purchase-options', (data: Options) => ({ ...data, ...changes }));
const withOrder = (changes: Partial<typeof DEMO_ORDER>) =>
  answer('/orders/', () => ({ ...DEMO_ORDER, ...changes }));

const add = (user: User, name: string) =>
  user.click(screen.getByRole('button', { name: `Añadir uno de ${name}` }));
const next = (user: User, name: RegExp) =>
  user.click(within(step(name)).getByRole('button', { name: 'Continuar' }));

describe('Buy', () => {
  beforeEach(() => {
    sessionStorage.clear();
    signInMockCustomer();
  });
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión se eligen producto y punto, y la cuenta se pide al decir quién recoge', async () => {
    const user = userEvent.setup();
    sessionStorage.clear();
    const get = vi.spyOn(apiClient, 'get');
    const { container, unmount } = await renderBuy('/buy?product=cilindro-nuevo-10kg');

    expect(step(WHAT)).toHaveTextContent('Puedes comprar hasta 2 por pedido.');
    // Para recargar hay que tener cilindros, y eso solo se sabe con la cuenta.
    expect(screen.getByRole('button', { name: 'Añadir uno de Recarga de 10 kg' })).toBeDisabled();
    expect(within(step(WHAT)).getByRole('link', { name: 'Inicia sesión' })).toHaveAttribute(
      'href',
      '/login?next=%2Fbuy%3Fproduct%3Drecarga-10kg',
    );
    await next(user, WHAT);
    const pickup = within(step(WHERE));
    await user.selectOptions(
      pickup.getByRole('combobox', { name: /municipio/ }),
      'Abreus (Cienfuegos)',
    );
    expect(pickup.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked();
    expect(pickup.getByText('Crea tu cuenta para decir quién lo recoge')).toBeInTheDocument();
    expect(pickup.queryByRole('textbox')).not.toBeInTheDocument();
    expect(pickup.queryByRole('button', { name: 'Continuar' })).not.toBeInTheDocument();
    expect(pickup.getByRole('link', { name: 'Crear una cuenta' })).toHaveAttribute(
      'href',
      '/signup?next=%2Fbuy',
    );
    expect(get).not.toHaveBeenCalledWith('/accounts/me/contacts');
    expect(await axe(container)).toHaveNoViolations();
    unmount();

    // Ya con su cuenta, sigue en el mismo paso y con lo que había elegido.
    signInMockCustomer();
    await renderBuy();
    isOpen(WHERE);
    expect(step(WHAT)).toHaveTextContent('Cilindro nuevo con gas × 1');
    expect(screen.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked();
  });

  it('sin sesión no guarda una recarga que no se puede comprar', async () => {
    sessionStorage.clear();
    await renderBuy('/buy?product=recarga-10kg');

    expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('0');
    expect(sessionStorage.getItem('comgas.purchase')).toBeNull();
  });

  it('para repetir un pedido hay que entrar, y se vuelve a repetirlo', async () => {
    sessionStorage.clear();
    mount('/buy?repeat=ABCDEFGHJK');

    expect(await screen.findByText('Inicia sesión para repetir el pedido')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveAttribute(
      'href',
      '/login?next=%2Fbuy%3Frepeat%3DABCDEFGHJK',
    );
  });

  it('con la cuenta de un gestor no se puede comprar', async () => {
    answer('/accounts/me', (data: object) => ({ ...data, role: 'Manager' }));
    mount();

    expect(await screen.findByText(/Con una cuenta de gestión no se puede/)).toBeInTheDocument();
  });

  it('son tres pasos y empieza por los productos, sin formularios ni contratos', async () => {
    const { container } = await renderBuy();

    expect(screen.getByRole('heading', { level: 1, name: 'Comprar' })).toBeInTheDocument();
    isOpen(WHAT);
    expect(step(WHERE)).not.toHaveAttribute('aria-current');
    expect(step(PAY)).not.toHaveAttribute('aria-current');
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
    expect(screen.queryByRole('checkbox')).not.toBeInTheDocument();
    expect(container).not.toHaveTextContent(/contrato|CG-/i);
    expect(screen.getByRole('complementary', { name: 'Resumen' })).toHaveTextContent(
      'Todavía no has elegido',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('hasta dos cilindros nuevos por pedido, tenga los que tenga, y una recarga por cada uno suyo', async () => {
    const user = userEvent.setup();
    await renderBuy();

    const services = within(step(WHAT));
    expect(services.getByText(/hasta 2 por pedido/)).toBeInTheDocument();
    await add(user, 'Cilindro nuevo con gas');
    await add(user, 'Cilindro nuevo con gas');
    expect(
      services.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }),
    ).toBeDisabled();
    await add(user, 'Recarga de 10 kg');
    expect(services.getByText(/tiene que llevar uno de tus cilindros/)).toBeInTheDocument();
    expect(screen.getByRole('complementary', { name: 'Resumen' })).toHaveTextContent(/249\sUS\$/);
  });

  it('sin cilindros no deja recargar', async () => {
    answer('/purchase-options', (data: Options) => ({
      ...data,
      heldCylindersQuantity: 0,
      options: data.options.map((option) =>
        option.type === 'Refill' ? { ...option, maxItemsQuantity: 0 } : option,
      ),
    }));
    await renderBuy();

    expect(
      screen.getByText('Aún no tienes cilindros: compra primero un cilindro nuevo.'),
    ).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Añadir uno de Recarga de 10 kg' })).toBeDisabled();
  });

  it('pide al menos un producto para continuar', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await next(user, WHAT);

    expect(screen.getByRole('alert')).toHaveTextContent(
      'Elige al menos un producto para continuar.',
    );
  });

  it('el punto y la persona de la última vez ya salen marcados', async () => {
    const user = userEvent.setup();
    const { container } = await renderBuy('/buy?product=recarga-10kg');
    expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('1');
    await next(user, WHAT);

    const pickup = within(step(WHERE));
    expect(pickup.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked();
    expect(pickup.getByText('El de la última vez')).toBeInTheDocument();
    expect(pickup.getByRole('radio', { name: /Yamila Rodríguez López/ })).toBeChecked();
    expect(await axe(container)).toHaveNoViolations();

    await next(user, WHERE);
    isOpen(PAY);
    expect(step(WHERE)).toHaveTextContent('COMGAS Abreus · Recoge Yamila Rodríguez López');
    expect(screen.getByRole('complementary', { name: 'Resumen' })).toHaveTextContent(
      'Recoges en COMGAS Abreus',
    );
  });

  it('solo deja elegir los puntos que ofrecen todo lo elegido', async () => {
    const user = userEvent.setup();
    await renderBuy();
    await add(user, 'Recarga de 10 kg');
    await add(user, 'Módulo de instalación');
    await next(user, WHAT);

    const pickup = within(step(WHERE));
    await user.selectOptions(
      pickup.getByRole('combobox', { name: /municipio/ }),
      'Cruces (Cienfuegos)',
    );
    // El único que vale se marca solo.
    expect(pickup.getByRole('radio', { name: /COMGAS Cruces/ })).toBeChecked();
    expect(pickup.getByRole('radio', { name: /COMGAS Mal Tiempo/ })).toBeDisabled();
    expect(pickup.getByText('No ofrece: Módulo de instalación')).toBeInTheDocument();

    // Sin el módulo valen los dos: hay que elegir.
    await user.click(within(step(WHAT)).getByRole('button', { name: /Cambiar/ }));
    await user.click(screen.getByRole('button', { name: 'Quitar uno de Módulo de instalación' }));
    await next(user, WHAT);
    const place = within(step(WHERE)).getByRole('combobox', { name: /municipio/ });
    await user.selectOptions(place, 'Abreus (Cienfuegos)');
    await user.selectOptions(place, 'Cruces (Cienfuegos)');
    await next(user, WHERE);
    expect(screen.getByRole('alert')).toBeInTheDocument();
    await user.click(screen.getByRole('radio', { name: /COMGAS Mal Tiempo/ }));
    await next(user, WHERE);
    isOpen(PAY);
  });

  /** Agotado en los puntos que se digan. */
  const withSoldOut = (
    slug: string,
    isAt: (name: string) => boolean,
    dateAt: (name: string) => string | undefined = () => undefined,
  ) => {
    const { productId } = PRODUCTS.find((product) => product.slug === slug)!;
    answer('/pickup-points', (points: Schemas['PickupPointDto'][]) =>
      points.map((point) => {
        const backOnSaleOn = dateAt(point.name);
        return {
          ...point,
          soldOutProductIds: isAt(point.name) ? [productId] : [],
          backOnSaleDates: backOnSaleOn ? [{ productId, backOnSaleOn }] : [],
        };
      }),
    );
  };

  it('un punto donde se ha agotado se ve pero no se puede elegir', async () => {
    const user = userEvent.setup();
    withSoldOut(
      'cilindro-nuevo-10kg',
      (name) => name === 'COMGAS Cruces',
      () => '2027-01-05',
    );
    const { container } = await renderBuy('/buy?product=cilindro-nuevo-10kg');
    await next(user, WHAT);

    const pickup = within(step(WHERE));
    await user.selectOptions(
      pickup.getByRole('combobox', { name: /municipio/ }),
      'Cruces (Cienfuegos)',
    );
    expect(pickup.getByRole('radio', { name: /COMGAS Cruces/ })).toBeDisabled();
    expect(pickup.getByRole('radio', { name: /COMGAS Mal Tiempo/ })).toBeChecked();
    expect(
      pickup.getByText(
        'Agotado aquí por ahora: Cilindro nuevo con gas. Disculpa las molestias: vuelve a la venta el 5 ene 2027.',
      ),
    ).toBeInTheDocument();
    expect(pickup.queryByText(/No ofrece/)).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('lo agotado en todos los puntos no se puede añadir', async () => {
    withSoldOut('cilindro-nuevo-10kg', () => true);
    await renderBuy();

    expect(
      screen.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }),
    ).toBeDisabled();
    expect(step(WHAT)).toHaveTextContent('Agotado por ahora. Disculpa las molestias.');
  });

  it('de lo agotado en todos los puntos dice el primer día que vuelve', async () => {
    withSoldOut(
      'cilindro-nuevo-10kg',
      () => true,
      (name) => ({ 'COMGAS Cruces': '2027-01-08', 'COMGAS Mal Tiempo': '2027-01-05' })[name],
    );
    await renderBuy();

    expect(step(WHAT)).toHaveTextContent('vuelve a la venta el 5 ene 2027');
  });

  it('recoge otra persona: se guarda en la lista al continuar', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    await renderBuy('/buy?product=recarga-10kg');
    await next(user, WHAT);
    const pickup = within(step(WHERE));

    await user.click(pickup.getByRole('radio', { name: /Otra persona/ }));
    await user.click(pickup.getByRole('radio', { name: /María Pérez García/ }));
    expect(pickup.queryByRole('textbox')).not.toBeInTheDocument();
    await user.click(pickup.getByRole('radio', { name: /Otra persona/ }));

    // Sin punto se ven todos los avisos a la vez y no se guarda nada.
    const place = pickup.getByRole('combobox', { name: /municipio/ });
    await user.selectOptions(place, 'Cruces (Cienfuegos)');
    await next(user, WHERE);
    expect(await pickup.findAllByText('Este campo es obligatorio.')).toHaveLength(3);
    expect(post).not.toHaveBeenCalled();
    await user.selectOptions(place, 'Abreus (Cienfuegos)');

    await user.type(pickup.getByRole('textbox', { name: /Nombre/ }), 'Pedro Gómez');
    await user.type(pickup.getByRole('textbox', { name: /Carné/ }), '90010154321');
    await user.type(pickup.getByRole('textbox', { name: /Teléfono/ }), '5 123 456');
    await next(user, WHERE);
    expect(await pickup.findByText(/Revisa el teléfono/)).toBeInTheDocument();
    await user.type(pickup.getByRole('textbox', { name: /Teléfono/ }), '7');
    await next(user, WHERE);
    await waitFor(() => isOpen(PAY));
    expect(step(WHERE)).toHaveTextContent('Recoge Pedro Gómez');

    await user.click(within(step(WHERE)).getByRole('button', { name: /Cambiar/ }));
    expect(screen.getByRole('radio', { name: /Pedro Gómez/ })).toBeChecked();
  });

  it('si va un mensajero, se elige a otra persona de la lista y va en el pedido', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    const { container } = await renderBuy('/buy?product=recarga-10kg');
    await next(user, WHAT);
    const pickup = within(step(WHERE));

    await user.click(pickup.getByRole('checkbox', { name: /mensajero/ }));
    const messenger = within(pickup.getByRole('group', { name: '¿Quién es el mensajero?' }));
    // No puede ser la misma persona.
    expect(messenger.queryByRole('radio', { name: chosen })).not.toBeInTheDocument();
    await next(user, WHERE);
    expect(await pickup.findByText('Elige al mensajero.')).toBeInTheDocument();
    isOpen(WHERE);
    expect(await axe(container)).toHaveNoViolations();

    await user.click(messenger.getByRole('radio', { name: other }));
    await next(user, WHERE);
    await waitFor(() => isOpen(PAY));
    expect(step(WHERE)).toHaveTextContent(
      `Recoge ${DEMO_CONTACTS[0].fullName}, en nombre de ${DEMO_CONTACTS[1].fullName}`,
    );
    expect(JSON.parse(sessionStorage.getItem('comgas.purchase')!)).toMatchObject({
      messengerContactId: DEMO_CONTACTS[0].contactId,
    });

    const payer = within(step(PAY));
    await user.click(payer.getByRole('checkbox', { name: /condiciones de venta/ }));
    await user.click(payer.getByRole('button', { name: /Pagar 39/ }));
    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        '/orders',
        expect.objectContaining({
          contactId: DEMO_CONTACTS[1].contactId,
          messengerContactId: DEMO_CONTACTS[0].contactId,
        }),
      ),
    );
  });

  it('si al final no va un mensajero, se desmarca y no va en el pedido', async () => {
    const user = userEvent.setup();
    await renderBuy('/buy?product=recarga-10kg');
    await next(user, WHAT);
    const pickup = within(step(WHERE));
    const toggle = pickup.getByRole('checkbox', { name: /mensajero/ });

    await user.click(toggle);
    await user.click(
      within(pickup.getByRole('group', { name: '¿Quién es el mensajero?' })).getByRole('radio', {
        name: other,
      }),
    );
    await user.click(toggle);
    await next(user, WHERE);

    await waitFor(() => isOpen(PAY));
    expect(step(WHERE)).toHaveTextContent(`Recoge ${DEMO_CONTACTS[1].fullName}`);
    expect(step(WHERE)).not.toHaveTextContent('en nombre de');
    expect(JSON.parse(sessionStorage.getItem('comgas.purchase')!)).not.toHaveProperty(
      'messengerContactId',
    );
  });

  it('quien recoge y el mensajero pueden ser nuevos: si falla el segundo, no se repite el primero', async () => {
    const user = userEvent.setup();
    sessionStorage.setItem('comgas.mock-contacts', '[]');
    const post = vi.spyOn(apiClient, 'post');
    await renderBuy('/buy?product=recarga-10kg');
    await next(user, WHAT);
    const pickup = within(step(WHERE));
    await user.click(pickup.getByRole('checkbox', { name: /mensajero/ }));
    const person = within(pickup.getByRole('group', { name: '¿Quién lo recoge?' }));
    const messenger = within(pickup.getByRole('group', { name: '¿Quién es el mensajero?' }));
    const fill = async (group: typeof person, name: string, id: string) => {
      await user.type(group.getByRole('textbox', { name: /Nombre/ }), name);
      await user.type(group.getByRole('textbox', { name: /Carné/ }), id);
      await user.type(group.getByRole('textbox', { name: /Teléfono/ }), '51234567');
    };

    // Los avisos de los dos salen a la vez, y no se guarda a nadie.
    await fill(person, 'Pedro Gómez', '90010154321');
    await next(user, WHERE);
    expect(await messenger.findAllByText('Este campo es obligatorio.')).toHaveLength(3);
    await waitFor(() => expect(messenger.getByRole('textbox', { name: /Nombre/ })).toHaveFocus());
    expect(post).not.toHaveBeenCalled();

    // El mismo carné no vale para los dos.
    await fill(messenger, 'Luis Mensajero', '90010154321');
    await next(user, WHERE);
    expect(await messenger.findByRole('alert')).toBeInTheDocument();
    expect(person.getByRole('radio', { name: /Pedro Gómez/ })).toBeChecked();
    isOpen(WHERE);

    const id = messenger.getByRole('textbox', { name: /Carné/ });
    await user.clear(id);
    await user.type(id, '88020254321');
    await next(user, WHERE);
    await waitFor(() => isOpen(PAY));
    expect(step(WHERE)).toHaveTextContent('Recoge Luis Mensajero, en nombre de Pedro Gómez');
    const saved = post.mock.calls.filter(([url]) => url === '/accounts/me/contacts');
    expect(saved.map(([, body]) => (body as Schemas['ContactForm']).nationalId)).toEqual([
      '90010154321',
      '90010154321',
      '88020254321',
    ]);
  });

  it('primera compra desde Cuba: hay que elegir el municipio y sus datos ya salen puestos', async () => {
    const scrolled = vi.fn();
    // jsdom no lo tiene.
    Object.defineProperty(Element.prototype, 'scrollIntoView', {
      value: scrolled,
      configurable: true,
    });
    onTestFinished(() => void Reflect.deleteProperty(Element.prototype, 'scrollIntoView'));
    const user = userEvent.setup();
    sessionStorage.setItem('comgas.mock-contacts', '[]');
    withOptions({ hasContract: false, suggestedContactId: null, suggestedPickupPointId: null });
    const get = apiClient.get.bind(apiClient);
    vi.spyOn(apiClient, 'get').mockImplementation((async (url: string, config?: object) => {
      const response = await get<object>(url, config);
      return url === '/accounts/me'
        ? { ...response, data: { ...response.data, countryId: 'CU', phone: '+5351234567' } }
        : response;
    }) as typeof apiClient.get);
    await renderBuy('/buy?product=cilindro-nuevo-10kg');
    await next(user, WHAT);

    const pickup = within(step(WHERE));
    expect(pickup.getByText(/Queda guardado para la próxima vez/)).toBeInTheDocument();
    expect(pickup.queryByRole('radio')).not.toBeInTheDocument();
    expect(pickup.getByRole('textbox', { name: /Nombre/ })).toHaveValue('Lucía Rodríguez');
    expect(pickup.getByRole('textbox', { name: /Teléfono/ })).toHaveValue('51234567');
    await user.type(pickup.getByRole('textbox', { name: /Carné/ }), '90010154321');
    await next(user, WHERE);
    // El aviso está arriba y «Continuar» abajo: se va hasta él.
    const place = pickup.getByRole('combobox', { name: /municipio/ });
    await waitFor(() => expect(place).toHaveFocus());
    expect(place).toHaveAccessibleDescription('Elige el municipio donde se recogerá el pedido.');
    expect(scrolled).toHaveBeenLastCalledWith({ block: 'center' });
    isOpen(WHERE);
    await user.selectOptions(
      pickup.getByRole('combobox', { name: /municipio/ }),
      'Abreus (Cienfuegos)',
    );
    await next(user, WHERE);
    await waitFor(() => isOpen(PAY));
  });

  it('repite un pedido igual que entonces: directo a pagar, sin lo que hubiera a medias', async () => {
    const user = userEvent.setup();
    sessionStorage.setItem('comgas.purchase', JSON.stringify({ lines: { x: 3 } }));
    await renderBuy(`/buy?repeat=${DEMO_ORDER.reservationCode}`);

    isOpen(PAY);
    expect(screen.getByRole('button', { name: /Pagar 39/ })).toBeInTheDocument();
    expect(step(WHAT)).toHaveTextContent('Recarga de 10 kg × 1');
    expect(step(WHERE)).toHaveTextContent('COMGAS Abreus · Recoge Yamila Rodríguez López');
    await user.click(within(step(WHERE)).getByRole('button', { name: /Cambiar/ }));
    isOpen(WHERE);
  });

  it('al repetir pone solo lo que se puede comprar ahora, y lo dice', async () => {
    withOrder({
      pickupPoint: null as never,
      lines: [
        { ...DEMO_ORDER.lines[0], itemsQuantity: 5 },
        { ...DEMO_ORDER.lines[0], slug: 'retirado', itemsQuantity: 1 },
      ],
    });
    await renderBuy(`/buy?repeat=${DEMO_ORDER.reservationCode}`);

    isOpen(WHAT);
    expect(screen.getByText(/No todo lo de aquel pedido/)).toBeInTheDocument();
    expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('1');
  });

  it('al repetir, si esa persona ya no está en la lista se empieza por el principio', async () => {
    sessionStorage.setItem('comgas.mock-contacts', JSON.stringify(DEMO_CONTACTS.slice(0, 1)));
    await renderBuy(`/buy?repeat=${DEMO_ORDER.reservationCode}`);

    isOpen(WHAT);
    expect(screen.queryByText(/No todo lo de aquel pedido/)).not.toBeInTheDocument();
  });

  it('al repetir un pedido con mensajero, vuelve a ir el mismo', async () => {
    sessionStorage.setItem(
      'comgas.mock-orders',
      JSON.stringify([
        {
          ...DEMO_ORDER,
          reservationCode: 'CNMENSAJER',
          messenger: { ...DEMO_CONTACTS[0], nationalIdMasked: '' },
        },
      ]),
    );
    await renderBuy('/buy?repeat=CNMENSAJER');

    isOpen(PAY);
    expect(step(WHERE)).toHaveTextContent(`Recoge ${DEMO_CONTACTS[0].fullName}, en nombre de`);
  });

  it('si el pedido que se repite no es de la cuenta, se compra desde cero', async () => {
    await renderBuy('/buy?repeat=ZZZZZZZZZZ');

    isOpen(WHAT);
    expect(screen.getByRole('group', { name: 'Recarga de 10 kg' })).toHaveTextContent('0');
  });

  it('con el servicio suspendido lo explica; otro fallo se dice aparte', async () => {
    const get = apiClient.get.bind(apiClient);
    let error = new ApiError(409, { code: 'ContractNotActive' });
    vi.spyOn(apiClient, 'get').mockImplementation(((url: string, config?: object) =>
      url === '/purchase-options'
        ? Promise.reject(error)
        : get(url, config)) as typeof apiClient.get);
    const { unmount } = mount();
    expect(await screen.findByText('Ahora no puedes comprar')).toBeInTheDocument();
    expect(screen.queryByRole('region', { name: WHAT })).not.toBeInTheDocument();
    unmount();

    error = new ApiError(404);
    mount();
    expect(await screen.findByText('No hemos podido preparar la compra')).toBeInTheDocument();
  });

  /** Una recarga, con el punto y la persona de siempre, hasta los datos de pago. */
  const goToPay = async (user: User) => {
    await renderBuy('/buy?product=recarga-10kg');
    await next(user, WHAT);
    await next(user, WHERE);
    return within(step(PAY));
  };

  it('Pagar crea el pedido una sola vez, con quién lo recoge, y lleva a la pasarela', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    const payer = await goToPay(user);
    const pay = payer.getByRole('button', { name: /Pagar 39/ });

    // Una sola casilla; sin aceptarla no se envía nada.
    expect(payer.getAllByRole('checkbox')).toHaveLength(1);
    await user.click(pay);
    expect(await payer.findByText('Tienes que aceptar las condiciones.')).toBeInTheDocument();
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
    post.mockRejectedValueOnce(new ApiError(409, { code: 'ProductSoldOut' }));
    await user.click(pay);
    expect(await payer.findByText(/se acaba de agotar en ese punto/)).toBeInTheDocument();
    await user.type(payer.getByRole('textbox', { name: /Nombre/ }), ' Pérez');
    await user.click(pay);

    await waitFor(() =>
      expect(post).toHaveBeenLastCalledWith(expect.stringMatching(/^\/orders\/\w+\/payments$/)),
    );
    const sent = post.mock.calls
      .filter(([url]) => url === '/orders')
      .map(([, body]) => body as Schemas['PlaceOrderCommand']);
    expect(sent).toHaveLength(4);
    expect(sent[1].idempotencyKey).toBe(sent[0].idempotencyKey);
    expect(sent[3].idempotencyKey).not.toBe(sent[0].idempotencyKey);
    expect(sent[0]).toMatchObject({
      pickupPointId: DEMO_ORDER.pickupPoint.pickupPointId,
      contactId: DEMO_CONTACTS[1].contactId,
      payer: { fullName: 'Lucía Rodríguez', countryId: 'ES' },
      languageCode: 'es',
      acceptsTerms: true,
    });
    await waitFor(() => expect(sessionStorage.getItem('comgas.purchase')).toBeNull());
  });

  it('donde no hay pasarela, Pagar sigue desactivado', async () => {
    withOptions({ isPaymentAvailable: false });
    const payer = await goToPay(userEvent.setup());

    const pay = payer.getByRole('button', { name: /Pagar 39/ });
    expect(pay).toBeDisabled();
    expect(pay).toHaveAccessibleDescription('El pago en línea estará disponible próximamente');
    expect(payer.getByText(/una vez entregado no se devuelve/)).toBeInTheDocument();
  });

  it('el pagador sale relleno con la cuenta y se valida al salir de cada campo', async () => {
    const user = userEvent.setup();
    const payer = await goToPay(user);

    expect(payer.getByRole('combobox', { name: /País/ })).toHaveValue('ES');
    expect(payer.getByRole('textbox', { name: /Teléfono/ })).toHaveValue('600000000');
    expect(payer.getByDisplayValue('Lucía Rodríguez')).toBeInTheDocument();
    await user.type(payer.getByRole('textbox', { name: /Correo/ }), 'no-es-correo');
    await user.tab();
    expect(
      await payer.findByText('Escribe un correo válido, por ejemplo nombre@correo.com.'),
    ).toBeInTheDocument();

    // Al pagar, se va al primer campo con aviso.
    await user.click(payer.getByRole('button', { name: /Pagar/ }));
    await waitFor(() => expect(payer.getByRole('textbox', { name: /Correo/ })).toHaveFocus());
  });

  it('la compra en curso sobrevive a una recarga, sin datos del pagador', async () => {
    const user = userEvent.setup();
    const { unmount } = await renderBuy();
    await add(user, 'Módulo de instalación');
    await next(user, WHAT);
    await user.click(screen.getByRole('radio', { name: /María Pérez García/ }));

    const stored = JSON.parse(sessionStorage.getItem('comgas.purchase')!);
    expect(stored).toMatchObject({ contactId: DEMO_CONTACTS[0].contactId });
    expect(stored).not.toHaveProperty('payer');
    unmount();

    await renderBuy();
    expect(screen.getByRole('group', { name: 'Módulo de instalación' })).toHaveTextContent('1');
    await next(user, WHAT);
    expect(screen.getByRole('radio', { name: /María Pérez García/ })).toBeChecked();
  });

  it('se traduce al inglés', async () => {
    await renderBuy('/buy', 'en');

    expect(screen.getByRole('heading', { level: 1, name: 'Buy' })).toBeInTheDocument();
    expect(screen.getByText(/up to 2 per order/)).toBeInTheDocument();
  });
});
