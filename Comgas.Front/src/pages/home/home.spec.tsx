import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { DELIVERY_STATISTICS } from 'data/delivery-statistics';
import { DEMO_ORDER } from 'data/demo-orders';
import { apiClient } from 'libs/api/api-client';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Home } from './home';

const servicesSection = () =>
  screen.getByRole('region', { name: 'Tres productos, precios claros' });

describe('Home', () => {
  it('presenta la plataforma con sus llamadas a la acción', () => {
    renderWithProviders(<Home />);

    expect(
      screen.getByRole('heading', {
        level: 1,
        name: 'Gas licuado para tu hogar o tu negocio en Cuba',
      }),
    ).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Comprar gas' })[0]).toHaveAttribute('href', '/buy');
    expect(screen.getByRole('link', { name: 'Cómo funciona' })).toHaveAttribute(
      'href',
      '/how-it-works',
    );
  });

  describe('repetir la última compra', () => {
    beforeEach(() => sessionStorage.clear());
    afterEach(() => {
      vi.restoreAllMocks();
      sessionStorage.clear();
    });

    it('a quien ya compró le ofrece repetirla con un clic', async () => {
      signInMockCustomer();
      const { container } = renderWithProviders(<Home />);

      expect(await screen.findByRole('link', { name: 'Repetir mi última compra' })).toHaveAttribute(
        'href',
        `/buy?repeat=${DEMO_ORDER.reservationCode}`,
      );
      expect(screen.getByText(/COMGAS Abreus · Recoge Yamila/)).toBeInTheDocument();
      expect(await axe(container)).toHaveNoViolations();
    });

    it('no cuenta lo que no se llegó a pagar', async () => {
      signInMockCustomer();
      const get = apiClient.get.bind(apiClient);
      const spy = vi.spyOn(apiClient, 'get').mockImplementation((async (
        url: string,
        config?: object,
      ) => {
        const response = await get<{ items: object[] }>(url, config);
        return url === '/orders'
          ? {
              ...response,
              data: {
                ...response.data,
                items: response.data.items.map((item) => ({ ...item, status: 'Placed' })),
              },
            }
          : response;
      }) as typeof apiClient.get);
      renderWithProviders(<Home />);

      await waitFor(() => expect(spy).toHaveBeenCalledWith('/orders', expect.anything()));
      await screen.findAllByRole('article');
      expect(screen.queryByRole('link', { name: /Repetir/ })).not.toBeInTheDocument();
    });

    it('sin sesión no pide los pedidos', async () => {
      const get = vi.spyOn(apiClient, 'get');
      renderWithProviders(<Home />);

      await screen.findAllByRole('article');
      expect(get).not.toHaveBeenCalledWith('/orders', expect.anything());
      expect(screen.queryByRole('link', { name: /Repetir/ })).not.toBeInTheDocument();
    });
  });

  it('muestra los tres servicios con su precio y enlace a su ficha', async () => {
    renderWithProviders(<Home />);

    const services = within(servicesSection());
    expect(await services.findAllByRole('article')).toHaveLength(3);
    expect(services.getByRole('link', { name: 'Cilindro nuevo con gas' })).toHaveAttribute(
      'href',
      '/products/cilindro-nuevo-10kg',
    );
    expect(services.getByText(/^105\sUS\$$/)).toBeInTheDocument();
    expect(services.getByText(/^39\sUS\$$/)).toBeInTheDocument();
    expect(services.getByText(/^20\sUS\$$/)).toBeInTheDocument();
  });

  it('explica cómo funciona en tres pasos', () => {
    renderWithProviders(<Home />);

    const steps = within(screen.getByRole('region', { name: 'Tu gas en tres pasos' }));
    expect(steps.getAllByRole('listitem')).toHaveLength(3);
    expect(steps.getByRole('heading', { name: 'Recoge con tu QR' })).toBeInTheDocument();
  });

  describe('buscador de puntos de entrega', () => {
    it('muestra los puntos de una provincia y filtra por municipio', async () => {
      const user = userEvent.setup();
      renderWithProviders(<Home />);
      const province = await screen.findByRole('combobox', { name: 'Provincia' });
      await waitFor(() => expect(province).toBeEnabled());

      await user.selectOptions(province, 'Cienfuegos');

      expect(await screen.findByText('9 puntos de entrega')).toBeInTheDocument();
      const municipality = screen.getByRole('combobox', { name: 'Municipio' });
      await waitFor(() => expect(municipality).toBeEnabled());

      await user.selectOptions(municipality, 'Abreus (1 punto)');

      expect(await screen.findByText('1 punto de entrega')).toBeInTheDocument();
      const point = screen.getByRole('heading', { name: 'COMGAS Abreus' }).closest('article')!;
      expect(within(point).getByText('Miércoles y viernes, de 08:00 a 16:00')).toBeInTheDocument();
      expect(within(point).getByText('(hora de Cuba)')).toBeInTheDocument();
    });

    it('solo ofrece las provincias y los municipios con puntos de entrega', async () => {
      const user = userEvent.setup();
      renderWithProviders(<Home />);
      const province = await screen.findByRole('combobox', { name: 'Provincia' });
      await waitFor(() => expect(province).toBeEnabled());

      expect(within(province).queryByRole('option', { name: /Holguín/ })).not.toBeInTheDocument();

      await user.selectOptions(province, 'La Habana');
      const municipality = screen.getByRole('combobox', { name: 'Municipio' });
      await waitFor(() => expect(municipality).toBeEnabled());

      expect(within(municipality).getByRole('option', { name: /Boyeros/ })).toBeInTheDocument();
      expect(within(municipality).queryByRole('option', { name: /Playa/ })).not.toBeInTheDocument();
    });
  });

  describe('contador de entregas', () => {
    afterEach(() => {
      DELIVERY_STATISTICS.deliveredCylindersTotal = 0;
      DELIVERY_STATISTICS.deliveredCylindersLastWeek = 0;
    });

    it('no aparece mientras no haya entregas reales', async () => {
      renderWithProviders(<Home />);

      await within(servicesSection()).findAllByRole('article');
      expect(
        screen.queryByRole('region', { name: 'Cilindros entregados' }),
      ).not.toBeInTheDocument();
    });

    it('aparece con la cifra de pedidos entregados cuando la hay', async () => {
      DELIVERY_STATISTICS.deliveredCylindersTotal = 1250;
      DELIVERY_STATISTICS.deliveredCylindersLastWeek = 48;
      renderWithProviders(<Home />);

      const counter = await screen.findByRole('region', { name: 'Cilindros entregados' });
      expect(counter).toHaveTextContent('1250');
      expect(counter).toHaveTextContent('48 en la última semana');
    });
  });

  it('se traduce al inglés', async () => {
    renderWithProviders(<Home />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'LPG for your home or business in Cuba' }),
    ).toBeInTheDocument();
    expect(await screen.findByText('$105')).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Buy gas' })[0]).toHaveAttribute('href', '/buy');
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Home />);
    await within(servicesSection()).findAllByRole('article');

    expect(await axe(container)).toHaveNoViolations();
  });
});
