import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import jsQR from 'jsqr';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { DeliverOrder } from './deliver-order';
import * as qrReader from './load-qr-reader';

vi.mock('jsqr', () => ({ default: vi.fn() }));

const manager = {
  userId: 'u-1',
  email: 'perucho@comgas.example',
  fullName: 'Perucho',
  role: 'Manager',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

const money = { amount: 39, currencyId: 'USD' };

const order = (overrides: object = {}) => ({
  reservationCode: 'ABCDEFGHJK',
  status: 'ReadyForPickup',
  createdAt: '2026-12-20T18:05:00Z',
  isNotCollected: false,
  isDelayed: false,
  statusSince: '2026-12-20T18:05:00Z',
  contactAttempts: [],
  contract: {
    contractNumber: 'CG-2026-000123-4',
  },
  holder: {
    holderFullName: 'María Pérez García',
    nationalId: '85010112345',
    phone: '+53 5 123 4567',
    email: 'maria@example.com',
    address: 'Calle 1',
  },
  fullPayer: { fullName: 'Ana Payer', email: 'ana@example.com', countryId: 'ES' },
  fullPickupPerson: {
    fullName: 'Pedro Autorizado',
    nationalId: '90020223456',
    phone: '+5355000009',
  },
  pickupPoint: null,
  lines: [
    {
      productId: 'p',
      slug: 'recarga-10kg',
      name: { es: 'Recarga de 10 kg', en: '10 kg refill' },
      itemsQuantity: 1,
      unitPrice: money,
      lineTotal: money,
    },
  ],
  subtotal: money,
  total: money,
  timeline: [],
  allowedStatuses: ['Incident'],
  expectedReturnedCylindersQuantity: 1,
  replaceableCylinders: [],
  canBeCancelled: true,
  isTest: false,
  refunded: { amount: 0, currencyId: 'USD' },
  refundable: { amount: 0, currencyId: 'USD' },
  rowVersion: 7,
  ...overrides,
});

const verification = (orderOverrides?: object, overrides: object = {}) => ({
  data: {
    order: order(orderOverrides),
    cylindersToDeliverQuantity: 1,
    heldCylinders: ['VACIO-1'],
    ...overrides,
  },
});

const renderPage = (route = '/account/deliver?order=ABCDEFGHJK') =>
  renderWithProviders(<DeliverOrder />, { route });

const typeCodes = async (user: ReturnType<typeof userEvent.setup>) => {
  await user.type(await screen.findByLabelText(/Código de recogida/), 'abc234');
  await user.click(screen.getByRole('button', { name: 'Comprobar' }));
};

const fillDelivery = async (user: ReturnType<typeof userEvent.setup>) => {
  await user.type(await screen.findByLabelText(/Número del cilindro/), 'lleno-1');
  await user.type(screen.getByLabelText(/Peso en la báscula/), '22,5');
  await user.click(screen.getByLabelText(/He comprobado el carné/));
};

describe('DeliverOrder', () => {
  beforeEach(() => {
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
  });

  it('con los códigos escritos se comprueba quién recoge y se entrega el pedido', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post').mockResolvedValueOnce(verification());
    const { container } = renderPage();
    await typeCodes(user);

    expect(post).toHaveBeenLastCalledWith('/management/pickup-codes/verifications', {
      verificationCode: 'abc234',
      reservationCode: 'ABCDEFGHJK',
    });
    expect(await screen.findByText('Pedro Autorizado')).toBeInTheDocument();
    expect(screen.getByText('Carné 90020223456')).toBeInTheDocument();
    expect(screen.getByText('1 × Recarga de 10 kg')).toBeInTheDocument();
    expect(screen.getByLabelText('VACIO-1')).toBeChecked();
    expect(await axe(container)).toHaveNoViolations();

    await fillDelivery(user);
    await user.type(screen.getByLabelText(/Tara/), '12.5');
    post.mockResolvedValueOnce({ data: order({ status: 'Delivered' }) });
    await user.click(screen.getByRole('button', { name: 'Entregar el pedido' }));

    expect(await screen.findByText('Pedido ABCDEFGHJK entregado.')).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith('/management/orders/ABCDEFGHJK/deliveries', {
      verificationCode: 'abc234',
      collector: { fullName: 'Pedro Autorizado', nationalId: '90020223456' },
      deliveredCylinders: [
        { serialNumber: 'lleno-1', grossWeightKilograms: 22.5, tareWeightKilograms: 12.5 },
      ],
      returnedCylinderSerialNumbers: ['VACIO-1'],
      checksConfirmed: true,
      rowVersion: 7,
    });
    await user.click(screen.getByRole('button', { name: 'Entregar otro pedido' }));
    expect(screen.getByRole('button', { name: 'Abrir la cámara' })).toBeInTheDocument();
  });

  it('no envía nada hasta que todo está relleno y marcado', async () => {
    const user = userEvent.setup();
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValueOnce(verification({}, { heldCylinders: ['VACIO-1', 'VACIO-2'] }));
    renderPage();
    await typeCodes(user);
    await user.type(await screen.findByLabelText(/Peso en la báscula/), '225');
    await user.type(screen.getByLabelText(/Tara/), 'doce');
    await user.click(screen.getByRole('button', { name: 'Entregar el pedido' }));

    expect(screen.getByText('Escribe el número del cilindro.')).toBeInTheDocument();
    expect(screen.getByText('Escribe un peso entre 5 y 40 kg.')).toBeInTheDocument();
    expect(screen.getByText('Escribe un peso entre 5 y 30 kg.')).toBeInTheDocument();
    expect(screen.getByText('Marca 1 cilindro vacío.')).toBeInTheDocument();
    expect(screen.getByText('Confírmalo para entregar el pedido.')).toBeInTheDocument();
    await user.click(screen.getByLabelText('VACIO-2'));
    expect(screen.queryByText('Marca 1 cilindro vacío.')).not.toBeInTheDocument();
    await user.click(screen.getByLabelText('VACIO-2'));
    expect(screen.getByText('Marca 1 cilindro vacío.')).toBeInTheDocument();
    expect(post).toHaveBeenCalledTimes(1);
  });

  describe('quién ha venido', () => {
    const messenger = {
      fullName: 'Luis Mensajero',
      nationalId: '88020254321',
      phone: '+5358888888',
    };
    const deliver = async (user: ReturnType<typeof userEvent.setup>) =>
      user.click(screen.getByRole('button', { name: 'Entregar el pedido' }));
    const sentCollector = (post: { mock: { calls: unknown[][] } }) =>
      (post.mock.calls.at(-1)![1] as { collector: unknown }).collector;

    it('con mensajero, él o el cliente final, y nadie más', async () => {
      const user = userEvent.setup();
      const post = vi
        .spyOn(apiClient, 'post')
        .mockResolvedValueOnce(verification({ fullMessenger: messenger }));
      const { container } = renderPage();
      await typeCodes(user);

      expect(await screen.findByRole('radio', { name: /Luis Mensajero/ })).toBeChecked();
      expect(screen.getByRole('radio', { name: /Pedro Autorizado/ })).not.toBeChecked();
      expect(screen.queryByRole('radio', { name: /Otra persona/ })).not.toBeInTheDocument();
      expect(await axe(container)).toHaveNoViolations();

      await fillDelivery(user);
      post.mockRejectedValueOnce(new ApiError(500));
      await deliver(user);
      expect(sentCollector(post)).toEqual({
        fullName: 'Luis Mensajero',
        nationalId: '88020254321',
      });

      await user.click(screen.getByRole('radio', { name: /Pedro Autorizado/ }));
      post.mockResolvedValueOnce({ data: order({ status: 'Delivered' }) });
      await deliver(user);
      expect(await screen.findByText('Pedido ABCDEFGHJK entregado.')).toBeInTheDocument();
      expect(sentCollector(post)).toEqual({
        fullName: 'Pedro Autorizado',
        nationalId: '90020223456',
      });
    });

    it('sin mensajero puede venir otra persona: se apuntan sus datos y se pide el otro carné', async () => {
      const user = userEvent.setup();
      const post = vi.spyOn(apiClient, 'post').mockResolvedValueOnce(verification());
      const { container } = renderPage();
      await typeCodes(user);
      await fillDelivery(user);
      await user.click(screen.getByRole('radio', { name: /Otra persona/ }));
      await deliver(user);

      expect(screen.getAllByText('Este campo es obligatorio.')).toHaveLength(2);
      expect(screen.getByText('Confírmalo para entregar el pedido.')).toBeInTheDocument();
      expect(post).toHaveBeenCalledTimes(1);
      expect(await axe(container)).toHaveNoViolations();

      await user.type(screen.getByRole('textbox', { name: /Nombre/ }), 'Ana Vecina');
      await user.type(screen.getByRole('textbox', { name: /Carné/ }), '87020254321');
      await deliver(user);
      expect(post).toHaveBeenCalledTimes(1);

      await user.click(screen.getByLabelText(/He visto también el carné de Pedro Autorizado/));
      post.mockResolvedValueOnce({ data: order({ status: 'Delivered' }) });
      await deliver(user);
      expect(await screen.findByText('Pedido ABCDEFGHJK entregado.')).toBeInTheDocument();
      expect(sentCollector(post)).toEqual({ fullName: 'Ana Vecina', nationalId: '87020254321' });
    });
  });

  it('explica qué cilindro falla y, si el pedido ha cambiado, vuelve a pedir el código', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post').mockResolvedValueOnce(verification());
    renderPage();
    await typeCodes(user);
    await fillDelivery(user);

    const submit = async (error: ApiError) => {
      post.mockRejectedValueOnce(error);
      await user.click(screen.getByRole('button', { name: 'Entregar el pedido' }));
    };
    await submit(
      new ApiError(409, { code: 'CylinderTareRequired', details: { serialNumber: 'LLENO-1' } }),
    );
    expect(
      await screen.findByText(
        'Es la primera vez que se entrega el cilindro LLENO-1: escribe su tara.',
      ),
    ).toBeInTheDocument();
    await submit(new ApiError(500));
    expect(await screen.findByText(/No hemos podido guardar la entrega/)).toBeInTheDocument();
    await submit(new ApiError(409, { code: 'ConcurrentUpdate' }));
    expect(await screen.findByText(/El pedido ha cambiado mientras tanto/)).toBeInTheDocument();
  });

  it('un código que no coincide, un pedido entregado o uno sin preparar no se entregan', async () => {
    const user = userEvent.setup();
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(409, { code: 'PickupCodeMismatch' }));
    renderPage();
    await typeCodes(user);
    expect(await screen.findByText(/El código no corresponde a ningún pedido/)).toBeInTheDocument();

    post.mockRejectedValueOnce(new ApiError(500));
    await user.click(screen.getByRole('button', { name: 'Comprobar' }));
    expect(await screen.findByText(/No hemos podido comprobar el código/)).toBeInTheDocument();

    post.mockRejectedValueOnce(new ApiError(409, { code: 'OrderAtAnotherPickupPoint' }));
    await user.click(screen.getByRole('button', { name: 'Comprobar' }));
    expect(await screen.findByText(/se recoge en otro punto de entrega/)).toBeInTheDocument();

    post.mockRejectedValueOnce(new ApiError(409, { code: 'PickupNotYetAvailable' }));
    await user.click(screen.getByRole('button', { name: 'Comprobar' }));
    expect(await screen.findByText(/no está en «Listo para recoger»/)).toBeInTheDocument();

    post.mockResolvedValueOnce(verification({ status: 'InWarehouse' }));
    await user.click(screen.getByRole('button', { name: 'Comprobar' }));
    expect(await screen.findByText(/el pedido está en «En almacén»/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ver el pedido' })).toHaveAttribute(
      'href',
      '/account/orders/ABCDEFGHJK',
    );
    expect(screen.queryByRole('button', { name: 'Entregar el pedido' })).not.toBeInTheDocument();
  });

  it('un módulo de instalación no lleva cilindros', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'post').mockResolvedValueOnce(
      verification(
        { expectedReturnedCylindersQuantity: 0 },
        { cylindersToDeliverQuantity: 0, heldCylinders: [] },
      ),
    );
    renderPage();
    await typeCodes(user);

    expect(await screen.findByLabelText('He comprobado el carné de quien recoge.')).toBeVisible();
    expect(screen.queryByText('Cilindros llenos que entregas')).not.toBeInTheDocument();
    expect(screen.queryByText('Cilindros vacíos que recibes')).not.toBeInTheDocument();
  });

  describe('con la cámara', () => {
    const stop = vi.fn();
    const getUserMedia = vi.fn();

    beforeEach(() => {
      stop.mockClear();
      getUserMedia.mockReset().mockResolvedValue({ getTracks: () => [{ stop }] });
      vi.stubGlobal('navigator', Object.assign(navigator, { mediaDevices: { getUserMedia } }));
      vi.spyOn(HTMLMediaElement.prototype, 'play').mockResolvedValue();
      vi.spyOn(HTMLVideoElement.prototype, 'videoWidth', 'get').mockReturnValue(1280);
      vi.spyOn(HTMLVideoElement.prototype, 'videoHeight', 'get').mockReturnValue(720);
      vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
        drawImage: vi.fn(),
        getImageData: () => ({ data: new Uint8ClampedArray(4), width: 640, height: 360 }),
      } as never);
    });

    it('lee el QR del pedido, sin hacer caso a otros, y apaga la cámara', async () => {
      const user = userEvent.setup();
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(verification());
      vi.mocked(jsQR)
        .mockReturnValueOnce(null)
        .mockReturnValueOnce({ data: 'https://example.com' } as never)
        .mockReturnValue({ data: 'CG1.ABCDEFGHJK.token' } as never);
      renderPage('/account/deliver');
      await user.click(await screen.findByRole('button', { name: 'Abrir la cámara' }));

      expect(await screen.findByText('Pedro Autorizado', {}, { timeout: 3000 })).toBeVisible();
      expect(post).toHaveBeenCalledTimes(1);
      expect(post).toHaveBeenCalledWith('/management/pickup-codes/verifications', {
        pickupCode: 'CG1.ABCDEFGHJK.token',
        reservationCode: undefined,
      });
      expect(stop).toHaveBeenCalled();
    });

    it('se puede cerrar, también mientras se enciende', async () => {
      const user = userEvent.setup();
      let ready: (stream: object) => void = () => undefined;
      getUserMedia.mockReturnValue(
        new Promise((resolve) => {
          ready = resolve;
        }),
      );
      renderPage();
      await user.click(await screen.findByRole('button', { name: 'Abrir la cámara' }));
      await user.click(screen.getByRole('button', { name: 'Cerrar la cámara' }));
      await act(async () => ready({ getTracks: () => [{ stop }] }));

      await waitFor(() => expect(stop).toHaveBeenCalled());
      expect(screen.getByRole('button', { name: 'Abrir la cámara' })).toBeInTheDocument();
    });

    it.each([
      ['sin permiso', 'NotAllowedError', /no tiene permiso para usar la cámara/],
      ['sin cámara', 'NotFoundError', /Este equipo no tiene cámara/],
      ['con la cámara ocupada', 'NotReadableError', /otro programa/],
      ['con otro fallo', 'AbortError', /No hemos podido usar la cámara/],
    ])('%s, dice qué pasa y propone escribir los códigos', async (_, name, message) => {
      const user = userEvent.setup();
      getUserMedia.mockRejectedValue(new DOMException('', name));
      renderPage();
      await user.click(await screen.findByRole('button', { name: 'Abrir la cámara' }));

      const notice = await screen.findByText(message);
      expect(notice).toHaveTextContent(/escrib(e|ir) los códigos/);
    });

    it('si no se descarga el lector, lo dice y apaga la cámara', async () => {
      const user = userEvent.setup();
      vi.spyOn(qrReader, 'loadQrReader').mockRejectedValue(new Error('sin red'));
      renderPage();
      await user.click(await screen.findByRole('button', { name: 'Abrir la cámara' }));

      expect(
        await screen.findByText(/No hemos podido descargar el lector de códigos/),
      ).toBeInTheDocument();
      expect(stop).toHaveBeenCalled();
    });
  });
});
