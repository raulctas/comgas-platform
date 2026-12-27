import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes, useLocation } from 'react-router-dom';

import { MUNICIPALITIES, PROVINCES } from 'data/coverage';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PickupPoints } from './pickup-points';

const id = (name: string) => PROVINCES.find((province) => province.name === name)!.provinceId;
const municipalityId = (name: string) =>
  MUNICIPALITIES.find((municipality) => municipality.name === name)!.municipalityId;

const LocationProbe = () => {
  const { search } = useLocation();
  return <output data-testid="search">{search}</output>;
};

const renderPage = (route = '/pickup-points', language = 'es') =>
  renderWithProviders(
    <Routes>
      <Route
        path="/pickup-points"
        element={
          <>
            <PickupPoints />
            <LocationProbe />
          </>
        }
      />
    </Routes>,
    { route, language },
  );

const provinceSelect = async () => {
  const select = await screen.findByRole('combobox', { name: 'Provincia' });
  await waitFor(() => expect(select).toBeEnabled());
  return select;
};

describe('PickupPoints', () => {
  it('al entrar muestra todos los puntos abiertos, por provincia', async () => {
    const user = userEvent.setup();
    const { container } = renderPage();

    expect(
      screen.getByRole('heading', { level: 1, name: 'Puntos de entrega' }),
    ).toBeInTheDocument();
    expect(
      await screen.findByRole('heading', { level: 2, name: '11 puntos de entrega' }),
    ).toBeInTheDocument();
    expect(screen.getAllByRole('article')).toHaveLength(11);
    expect(screen.getAllByRole('heading', { level: 3 }).map((item) => item.textContent)).toEqual([
      'Cienfuegos',
      'La Habana',
      'Sancti Spíritus',
    ]);
    expect(await axe(container)).toHaveNoViolations();

    const province = await provinceSelect();
    await user.selectOptions(province, 'Sancti Spíritus');
    expect(screen.getByTestId('search')).toHaveTextContent(`?province=${id('Sancti Spíritus')}`);
    expect(screen.getByRole('article')).toHaveTextContent('COMGAS Trinidad');

    await user.selectOptions(province, 'Todas las provincias');
    expect(screen.getAllByRole('article')).toHaveLength(11);
  });

  it('pide disculpas en el punto donde algo se ha agotado', async () => {
    const get = apiClient.get.bind(apiClient);
    const spy = vi.spyOn(apiClient, 'get').mockImplementation((async (
      url: string,
      config?: object,
    ) => {
      const response = await get(url, config);
      return url === '/pickup-points'
        ? {
            ...response,
            data: response.data.map((point: { name: string; availableProductIds: string[] }) =>
              point.name === 'COMGAS Cruces'
                ? { ...point, soldOutProductIds: point.availableProductIds }
                : point,
            ),
          }
        : response;
    }) as typeof apiClient.get);
    renderPage();
    expect(await screen.findAllByText(/^Agotado aquí por ahora: .* Disculpa/)).toHaveLength(1);
    spy.mockRestore();
  });

  it('si falla la carga, deja reintentar', async () => {
    const get = apiClient.get.bind(apiClient);
    const spy = vi
      .spyOn(apiClient, 'get')
      .mockImplementation(((url: string, config?: object) =>
        url === '/pickup-points'
          ? Promise.reject(new ApiError(500))
          : get(url, config)) as typeof apiClient.get);
    renderPage();

    const retry = await screen.findByRole('button', { name: 'Reintentar' });
    expect(screen.queryByRole('article')).not.toBeInTheDocument();
    spy.mockRestore();
    await userEvent.click(retry);
    expect(await screen.findAllByRole('article')).toHaveLength(11);
  });

  it('solo ofrece las provincias con servicio y los municipios con puntos', async () => {
    renderPage(`/pickup-points?province=${id('La Habana')}`);
    const province = await provinceSelect();

    expect(within(province).queryByRole('option', { name: /Holguín/ })).not.toBeInTheDocument();
    const municipality = screen.getByRole('combobox', { name: 'Municipio' });
    await waitFor(() =>
      expect(within(municipality).getByRole('option', { name: /Boyeros/ })).toBeInTheDocument(),
    );
    expect(within(municipality).queryByRole('option', { name: /Playa/ })).not.toBeInTheDocument();
  });

  it('elegir provincia y municipio muestra sus puntos con dirección, horario y servicios', async () => {
    const user = userEvent.setup();
    renderPage();

    await user.selectOptions(await provinceSelect(), 'Cienfuegos');
    expect(
      await screen.findByRole('heading', { level: 2, name: '9 puntos de entrega' }),
    ).toBeInTheDocument();

    const municipality = screen.getByRole('combobox', { name: 'Municipio' });
    await waitFor(() => expect(municipality).toBeEnabled());
    await user.selectOptions(municipality, 'Cumanayagua (1 punto)');

    expect(
      await screen.findByRole('heading', { level: 2, name: '1 punto de entrega' }),
    ).toBeInTheDocument();
    const card = within(screen.getByRole('article'));
    expect(card.getByRole('heading', { name: 'COMGAS Cumanayagua' })).toBeInTheDocument();
    expect(card.getByText('Dirección pendiente de confirmar, Cumanayagua')).toBeInTheDocument();
    expect(card.getByText('Sábado, de 08:00 a 16:00')).toBeInTheDocument();
    expect(
      await card.findByText('Cilindro nuevo con gas, Recarga de 10 kg y Módulo de instalación'),
    ).toBeInTheDocument();
  });

  it('marca los puntos provisionales', async () => {
    renderPage(
      `/pickup-points?province=${id('La Habana')}&municipality=${municipalityId('Boyeros')}`,
    );

    const card = within(await screen.findByRole('article'));
    expect(card.getByText('Datos provisionales')).toBeInTheDocument();
    expect(
      card.getByText('Dirección, horario y teléfono pendientes de confirmar.'),
    ).toBeInTheDocument();
  });

  it('si el municipio no tiene puntos, muestra los de la provincia y un enlace a contacto', async () => {
    renderPage(
      `/pickup-points?province=${id('La Habana')}&municipality=${municipalityId('Playa')}`,
    );

    expect(
      await screen.findByText('En Playa todavía no hay puntos de entrega'),
    ).toBeInTheDocument();
    expect(screen.getByText(/Te mostramos los de la provincia de La Habana/)).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Escríbenos' })[0]).toHaveAttribute(
      'href',
      '/contact',
    );
    expect(await screen.findByText('COMGAS Boyeros')).toBeInTheDocument();
  });

  it('si la provincia no tiene puntos, lo dice y enlaza a contacto', async () => {
    renderPage(`/pickup-points?province=${id('Matanzas')}`);

    expect(await screen.findByText('Todavía no entregamos en Matanzas')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Escríbenos' })).toHaveAttribute('href', '/contact');
    expect(screen.queryByRole('article')).not.toBeInTheDocument();
  });

  it('cambiar de provincia borra el municipio de la URL', async () => {
    const user = userEvent.setup();
    renderPage(
      `/pickup-points?province=${id('La Habana')}&municipality=${municipalityId('Boyeros')}`,
    );

    await user.selectOptions(await provinceSelect(), 'Cienfuegos');

    expect(screen.getByTestId('search')).toHaveTextContent(`?province=${id('Cienfuegos')}`);
    expect(screen.getByTestId('search')).not.toHaveTextContent('municipality');
  });

  it('se traduce al inglés', async () => {
    renderPage(
      `/pickup-points?province=${id('Cienfuegos')}&municipality=${municipalityId('Abreus')}`,
      'en',
    );

    expect(screen.getByRole('heading', { level: 1, name: 'Pickup points' })).toBeInTheDocument();
    const card = within(await screen.findByRole('article'));
    expect(card.getByText('Wednesday and Friday, 08:00 to 16:00')).toBeInTheDocument();
    expect(card.getByText('Provisional details')).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderPage(`/pickup-points?province=${id('Cienfuegos')}`);
    await screen.findAllByRole('article');

    expect(await axe(container)).toHaveNoViolations();
  });
});
