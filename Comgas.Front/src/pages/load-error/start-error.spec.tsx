import { render, screen } from '@testing-library/react';

import { axe } from 'test/axe';

import { StartError } from './start-error';

describe('StartError', () => {
  it('avisa en los dos idiomas sin necesitar las traducciones', async () => {
    const { container } = render(<StartError />);

    expect(
      screen.getByRole('heading', { level: 1, name: 'No hemos podido cargar la página' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: "We couldn't load the page" })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Reintentar · Try again' })).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });
});
