import { screen, within } from '@testing-library/react';
import { Route, Routes } from 'react-router-dom';

import { axe } from 'test/axe';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { renderWithProviders } from 'test/test-utils';

import { ProductDetail } from './product-detail';

const renderDetail = (slug: string, language = 'es') =>
  renderWithProviders(
    <Routes>
      <Route path="/products/:slug" element={<ProductDetail />} />
    </Routes>,
    { route: `/products/${slug}`, language },
  );

describe('ProductDetail', () => {
  it('muestra nombre, precio, qué incluye y el botón de comprar hacia /buy', async () => {
    renderDetail('recarga-10kg');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Recarga de 10 kg' }),
    ).toBeInTheDocument();
    expect(screen.getByText(/^39\sUS\$$/)).toBeInTheDocument();
    const includes = within(screen.getByRole('region', { name: 'Qué incluye' }));
    expect(includes.getAllByRole('listitem')).toHaveLength(3);
    expect(
      includes.getByText('Cambio de tu cilindro vacío por uno lleno en el punto de entrega'),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Comprar' })).toHaveAttribute(
      'href',
      '/buy?product=recarga-10kg',
    );
    expect(screen.getByRole('link', { name: 'Contrátate primero' })).toHaveAttribute(
      'href',
      '/contract',
    );
    expect(screen.getByText('Imagen ilustrativa')).toBeInTheDocument();
    expect(document.title).toBe('Recarga de 10 kg · COMGAS');
  });

  it('enlaza los otros dos servicios y las migas de pan', async () => {
    renderDetail('cilindro-nuevo-10kg');

    const others = within(await screen.findByRole('region', { name: 'Otros servicios' }));
    expect(await others.findAllByRole('article')).toHaveLength(2);
    expect(screen.getByRole('link', { name: 'Productos y servicios' })).toHaveAttribute(
      'href',
      '/products',
    );
    expect(
      screen.getByText('Cilindro nuevo con gas', { selector: '[aria-current]' }),
    ).toBeInTheDocument();
  });

  it('un servicio que no existe muestra la página 404', async () => {
    renderDetail('no-existe');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Página no encontrada' }),
    ).toBeInTheDocument();
    expect(document.title).toBe('Página no encontrada · COMGAS');
  });

  it('un servicio que ya no se vende lo dice y lleva a los otros', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/products') return { data: [] };
      throw new ApiError(404);
    });
    renderDetail('recarga-10kg');

    expect(await screen.findByText(/ahora mismo no está a la venta/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ver los otros servicios' })).toHaveAttribute(
      'href',
      '/products',
    );
    vi.restoreAllMocks();
  });

  it('se traduce al inglés', async () => {
    renderDetail('modulo-instalacion', 'en');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Installation kit' }),
    ).toBeInTheDocument();
    expect(screen.getByText('$20')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: "What's included" })).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderDetail('recarga-10kg');
    await screen.findByRole('heading', { level: 1 });

    expect(await axe(container)).toHaveNoViolations();
  });
});
