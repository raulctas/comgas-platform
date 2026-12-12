import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { NotFound } from 'pages/not-found';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PublicLayout } from './public-layout';

const renderLayout = (options: { route?: string; language?: string } = {}) =>
  renderWithProviders(
    <Routes>
      <Route element={<PublicLayout />}>
        <Route path="/" element={<h1>Portada</h1>} />
        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>,
    options,
  );

const menuButton = () => screen.getByRole('button', { name: 'Menú' });
const searchButton = () => screen.getByRole('button', { name: 'Buscar en la web' });

describe('PublicLayout', () => {
  it('tiene enlace para saltar al contenido, aviso de demostración, cabecera, contenido y pie', () => {
    renderLayout();

    expect(screen.getByRole('link', { name: 'Saltar al contenido' })).toHaveAttribute(
      'href',
      '#main-content',
    );
    expect(screen.getByRole('note', { name: 'Versión de demostración' })).toBeInTheDocument();
    expect(screen.getByRole('banner')).toBeInTheDocument();
    expect(screen.getByRole('main')).toHaveAttribute('id', 'main-content');
    expect(screen.getByRole('heading', { level: 1, name: 'Portada' })).toBeInTheDocument();
  });

  it('la cabecera lleva a contratar, comprar y la portada, y cambia de idioma', async () => {
    const user = userEvent.setup();
    renderLayout();
    const header = within(screen.getByRole('banner'));

    expect(header.getByRole('link', { name: 'Contratar' })).toHaveAttribute('href', '/contract');
    expect(header.getByRole('link', { name: 'Comprar' })).toHaveAttribute('href', '/buy');
    expect(header.getByRole('link', { name: /COMGAS/ })).toHaveAttribute('href', '/');

    await user.click(header.getByRole('button', { name: 'English' }));

    expect(await screen.findByRole('button', { name: 'Menu' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Skip to content' })).toBeInTheDocument();
  });

  it('el pie dice quién vende y quién entrega, con los textos legales', () => {
    renderLayout();
    const footer = within(screen.getByRole('contentinfo'));

    expect(footer.getByText('ENERGY & COMGAS SRL')).toBeInTheDocument();
    expect(footer.getByText('Vende y factura')).toBeInTheDocument();
    expect(footer.getByText('COMGAS SURL')).toBeInTheDocument();
    expect(footer.getByText('Entrega en Cuba')).toBeInTheDocument();
    expect(footer.getByRole('link', { name: 'Aviso legal' })).toHaveAttribute('href', '/legal');
    expect(footer.getByRole('link', { name: 'Política de privacidad' })).toHaveAttribute(
      'href',
      '/privacy',
    );
    expect(
      footer.getByRole('link', { name: 'Condiciones del servicio y de venta' }),
    ).toHaveAttribute('href', '/terms');
  });

  describe('menú', () => {
    it('se abre con los siete apartados y se cierra con Escape devolviendo el foco', async () => {
      const user = userEvent.setup();
      renderLayout();

      expect(menuButton()).toHaveAttribute('aria-expanded', 'false');
      await user.click(menuButton());

      expect(menuButton()).toHaveAttribute('aria-expanded', 'true');
      const menu = within(screen.getByRole('navigation', { name: 'Menú principal' }));
      expect(menu.getAllByRole('heading', { level: 2 })).toHaveLength(7);
      expect(menu.getByRole('link', { name: 'Puntos de entrega' })).toHaveAttribute(
        'href',
        '/pickup-points',
      );

      await user.keyboard('{Escape}');

      expect(screen.queryByRole('navigation', { name: 'Menú principal' })).not.toBeInTheDocument();
      expect(menuButton()).toHaveFocus();
    });

    it('se cierra al navegar a un apartado', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());
      await user.click(
        within(screen.getByRole('banner')).getByRole('link', { name: 'Preguntas frecuentes' }),
      );

      expect(screen.queryByRole('navigation', { name: 'Menú principal' })).not.toBeInTheDocument();
      expect(
        screen.getByRole('heading', { level: 1, name: 'Página no encontrada' }),
      ).toBeInTheDocument();
    });

    it('se cierra al pulsar fuera', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());
      await user.click(screen.getByRole('heading', { level: 1, name: 'Portada' }));

      expect(menuButton()).toHaveAttribute('aria-expanded', 'false');
    });

    it('no tiene problemas de accesibilidad abierto', async () => {
      const user = userEvent.setup();
      const { container } = renderLayout();

      await user.click(menuButton());

      expect(await axe(container)).toHaveNoViolations();
    });
  });

  describe('buscador', () => {
    it('al abrirse pone el foco en el campo, sugiere contenidos y cierra el menú', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());
      await user.click(searchButton());

      expect(screen.getByRole('searchbox', { name: '¿Qué buscas?' })).toHaveFocus();
      expect(screen.getByRole('status')).toHaveTextContent('Lo más buscado');
      expect(screen.getAllByRole('listitem')).not.toHaveLength(0);
      expect(menuButton()).toHaveAttribute('aria-expanded', 'false');
    });

    it('encuentra contenidos sin tener en cuenta tildes ni mayúsculas', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(searchButton());
      await user.type(screen.getByRole('searchbox'), 'MODULO');

      expect(screen.getByRole('link', { name: /Módulo de instalación/ })).toHaveAttribute(
        'href',
        '/products/modulo-instalacion',
      );
      expect(screen.getByRole('status')).toHaveTextContent('1 resultado');
    });

    it('avisa cuando no hay resultados', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(searchButton());
      await user.type(screen.getByRole('searchbox'), 'zzzz');

      expect(screen.getByRole('status')).toHaveTextContent('0 resultados');
      expect(screen.getByText(/No hemos encontrado nada/)).toBeInTheDocument();
    });

    it('se cierra al elegir un resultado y con Escape', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(searchButton());
      await user.type(screen.getByRole('searchbox'), 'horario');
      await user.click(
        within(screen.getByRole('banner')).getByRole('link', { name: /Puntos de entrega/ }),
      );

      await waitFor(() => expect(screen.queryByRole('searchbox')).not.toBeInTheDocument());

      await user.click(searchButton());
      await user.keyboard('{Escape}');

      expect(screen.queryByRole('searchbox')).not.toBeInTheDocument();
      expect(searchButton()).toHaveFocus();
    });

    it('no tiene problemas de accesibilidad abierto', async () => {
      const user = userEvent.setup();
      const { container } = renderLayout();

      await user.click(searchButton());
      await user.type(screen.getByRole('searchbox'), 'gas');

      expect(await axe(container)).toHaveNoViolations();
    });
  });
});
