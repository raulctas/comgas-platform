import { screen, within } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Safety } from './safety';

describe('Safety', () => {
  it('tiene un índice que empieza por la emergencia y enlaza a cada sección', () => {
    renderWithProviders(<Safety />);

    const index = within(screen.getByRole('navigation', { name: 'En esta guía' }));
    const links = index.getAllByRole('link');
    expect(links).toHaveLength(6);
    expect(links[0]).toHaveTextContent('Si hueles a gas');
    expect(links[0]).toHaveAttribute('href', '#emergency');
    expect(document.getElementById('emergency')).toBeInTheDocument();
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
