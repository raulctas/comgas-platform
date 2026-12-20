import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { DELIVERY_STATISTICS } from 'data/delivery-statistics';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Home } from './home';

const servicesSection = () =>
  screen.getByRole('region', { name: 'Tres servicios, precios claros' });

describe('Home', () => {
  it('presenta la plataforma con las dos llamadas a la acción', () => {
    renderWithProviders(<Home />);

    expect(
      screen.getByRole('heading', {
        level: 1,
        name: 'Gas licuado para tu hogar o tu negocio en Cuba',
      }),
    ).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Contratarme' })[0]).toHaveAttribute(
      'href',
      '/contract',
    );
    expect(
      screen.getAllByRole('link', { name: 'Comprar con mi número de contrato' })[0],
    ).toHaveAttribute('href', '/buy');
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

  it('dice quién vende y quién entrega', () => {
    renderWithProviders(<Home />);

    const who = within(screen.getByRole('region', { name: 'Dos empresas, cada una con su parte' }));
    expect(who.getByRole('heading', { name: 'ENERGY & COMGAS SRL' })).toBeInTheDocument();
    expect(who.getByRole('heading', { name: 'COMGAS SURL' })).toBeInTheDocument();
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
    expect(screen.getAllByRole('link', { name: 'Sign me up' })[0]).toHaveAttribute(
      'href',
      '/contract',
    );
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Home />);
    await within(servicesSection()).findAllByRole('article');

    expect(await axe(container)).toHaveNoViolations();
  });
});
