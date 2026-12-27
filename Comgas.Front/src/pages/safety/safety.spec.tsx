import { screen, within } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Safety } from './safety';

describe('Safety', () => {
  it('tiene un índice en el mismo orden que las secciones y enlaza a cada una', () => {
    renderWithProviders(<Safety />);

    const index = within(screen.getByRole('navigation', { name: 'En esta guía' }));
    const links = index.getAllByRole('link');
    const sections = Array.from(document.querySelectorAll('section[id]')).map(({ id }) => `#${id}`);
    expect(links).toHaveLength(6);
    expect(links.map((link) => link.getAttribute('href'))).toEqual(sections);
    expect(index.getByRole('link', { name: 'Si hueles a gas' })).toHaveAttribute(
      'href',
      '#emergency',
    );
  });

  it('destaca en el índice las secciones de aviso: la emergencia y lo que nunca debes hacer', () => {
    renderWithProviders(<Safety />);

    const index = within(screen.getByRole('navigation', { name: 'En esta guía' }));
    const highlighted = index
      .getAllByRole('listitem')
      .filter((item) => item.className !== '')
      .map((item) => within(item).getByRole('link').getAttribute('href'));
    expect(highlighted).toEqual(['#emergency', '#limits']);
  });

  it('recoge la guía del cliente con "cilindro" y la prueba del agua con jabón numerada', () => {
    renderWithProviders(<Safety />);

    const test = within(
      screen.getByRole('region', { name: 'La prueba de seguridad: agua con jabón' }),
    );
    expect(test.getByRole('list').tagName).toBe('OL');
    expect(test.getAllByRole('listitem')).toHaveLength(4);
    expect(document.body).not.toHaveTextContent(/bombona/i);
  });

  it('empieza por cuatro tarjetas con lo esencial, que llevan a su apartado', () => {
    renderWithProviders(<Safety />);

    expect(
      screen.getAllByRole('heading', { level: 3 }).map((heading) => heading.textContent),
    ).toEqual(['Uso correcto', 'Cómo llevarlo a casa', 'Advertencias', 'Si hueles a gas']);
    const links = [
      'Cómo colocar el cilindro',
      'Lo que nunca debes hacer',
      'Qué hacer, paso a paso',
    ];
    expect(
      links.map((name) => screen.getAllByRole('link', { name })[0].getAttribute('href')),
    ).toEqual(['#location', '#limits', '#emergency']);
    links.forEach((name) => {
      const id = screen.getAllByRole('link', { name })[0].getAttribute('href')!.slice(1);
      expect(document.getElementById(id)).toBeInTheDocument();
    });
    expect(screen.getByRole('link', { name: /bomberos en Cuba: 105/ })).toHaveAttribute(
      'href',
      'tel:105',
    );
  });

  it('ilustra cada tarjeta y la prueba del agua con jabón', () => {
    renderWithProviders(<Safety />);

    ['Uso correcto', 'Cómo llevarlo a casa', 'Advertencias', 'Si hueles a gas'].forEach((name) => {
      const card = screen.getByRole('heading', { level: 3, name }).closest('li')!;
      expect(within(card).getByRole('img')).toHaveAccessibleName();
    });
    const test = within(
      screen.getByRole('region', { name: 'La prueba de seguridad: agua con jabón' }),
    );
    expect(test.getByRole('img', { name: /espuma de jabón/ })).toBeInTheDocument();
    expect(test.getByText('Si las burbujas crecen, hay una fuga.')).toBeInTheDocument();
    expect(screen.getAllByRole('img')).toHaveLength(5);
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<Safety />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Gas cylinder safety' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 2, name: 'If you smell gas' })).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Safety />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
