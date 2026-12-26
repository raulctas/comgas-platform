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

  it('da el teléfono de guardia arriba, para llamar con un toque, y en la emergencia', () => {
    renderWithProviders(<Safety />);

    expect(screen.getByRole('link', { name: '+53 5 341 6335' })).toHaveAttribute(
      'href',
      'tel:+5353416335',
    );
    expect(
      within(screen.getByRole('region', { name: 'Si hueles a gas' })).getByText(/5 341 6335/),
    ).toBeInTheDocument();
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
