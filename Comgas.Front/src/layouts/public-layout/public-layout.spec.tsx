import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { MENU_SECTIONS } from 'constants/navigation';
import { apiClient } from 'libs/api/api-client';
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
  it('tiene enlace para saltar al contenido, cabecera, contenido y pie', () => {
    renderLayout();

    expect(screen.getByRole('link', { name: 'Saltar al contenido' })).toHaveAttribute(
      'href',
      '#main-content',
    );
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
    const menuDialog = () => screen.getByRole('dialog', { name: 'Menú' });
    const closeButton = () => within(menuDialog()).getByRole('button', { name: 'Cerrar menú' });

    it('se abre en un lateral con todos los enlaces y se cierra con Escape devolviendo el foco', async () => {
      const user = userEvent.setup();
      renderLayout();

      expect(menuButton()).toHaveAttribute('aria-expanded', 'false');
      await user.click(menuButton());

      expect(menuButton()).toHaveAttribute('aria-expanded', 'true');
      expect(closeButton()).toHaveFocus();
      const menu = within(screen.getByRole('navigation', { name: 'Menú principal' }));
      expect(menu.getAllByRole('heading', { level: 2 }).map((h) => h.textContent)).toEqual([
        'Productos y servicios',
        'Contratación y compras',
        'Localización y contactos',
        'Ayuda e información',
      ]);
      expect(menu.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual(
        MENU_SECTIONS.flatMap(({ items }) => items.map(({ to }) => to)),
      );

      await user.keyboard('{Escape}');

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(menuButton()).toHaveFocus();
    });

    it('sin sesión invita a identificarse', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());

      expect(screen.getByRole('link', { name: 'Hola, identifícate' })).toHaveAttribute(
        'href',
        '/login',
      );
    });

    it('con sesión saluda por el nombre y lleva a la cuenta', async () => {
      vi.spyOn(apiClient, 'get').mockResolvedValue({
        data: { userId: '1', email: 'ana@example.com', fullName: 'Ana Pérez', role: 'Customer' },
      });
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());

      expect(await screen.findByRole('link', { name: 'Hola, Ana' })).toHaveAttribute(
        'href',
        '/account',
      );
      vi.restoreAllMocks();
    });

    it('se cierra al navegar a un apartado', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());
      await user.click(
        within(screen.getByRole('banner')).getByRole('link', { name: 'Preguntas frecuentes' }),
      );

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(
        screen.getByRole('heading', { level: 1, name: 'Página no encontrada' }),
      ).toBeInTheDocument();
    });

    it('se cierra al pulsar el enlace de la página en la que ya se está', async () => {
      const user = userEvent.setup();
      renderLayout({ route: '/faq' });

      await user.click(menuButton());
      const current = within(menuDialog()).getByRole('link', { name: 'Preguntas frecuentes' });
      expect(current).toHaveAttribute('aria-current', 'page');
      await user.click(current);

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });

    it('se cierra con la X y al pulsar fuera, y mientras tanto la página no se desplaza', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(menuButton());
      expect(document.body).toHaveStyle({ overflow: 'hidden' });
      await user.click(closeButton());
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(document.body).not.toHaveStyle({ overflow: 'hidden' });

      await user.click(menuButton());
      // El primero es el fondo oscurecido; el segundo, la X.
      await user.click(screen.getAllByRole('button', { name: 'Cerrar menú' })[0]);
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(menuButton()).toHaveFocus();
    });

    it('el tabulador no sale del menú', async () => {
      const user = userEvent.setup();
      renderLayout();
      await user.click(menuButton());
      const greeting = screen.getByRole('link', { name: 'Hola, identifícate' });
      const last = within(menuDialog()).getByRole('link', { name: 'Preguntas frecuentes' });

      await user.tab({ shift: true });
      expect(greeting).toHaveFocus();
      await user.tab({ shift: true });
      expect(last).toHaveFocus();
      await user.tab();
      expect(greeting).toHaveFocus();
    });

    it('no tiene problemas de accesibilidad abierto', async () => {
      const user = userEvent.setup();
      const { container } = renderLayout();

      await user.click(menuButton());

      expect(await axe(container)).toHaveNoViolations();
    });
  });

  describe('buscador', () => {
    it('al abrirse pone el foco en el campo y sugiere contenidos', async () => {
      const user = userEvent.setup();
      renderLayout();

      await user.click(searchButton());

      expect(screen.getByRole('searchbox', { name: '¿Qué buscas?' })).toHaveFocus();
      expect(screen.getByRole('status')).toHaveTextContent('Lo más buscado');
      expect(screen.getAllByRole('listitem')).not.toHaveLength(0);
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
