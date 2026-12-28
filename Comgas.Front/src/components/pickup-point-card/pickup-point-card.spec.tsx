import { screen } from '@testing-library/react';

import type { PickupPoint } from 'interfaces/catalog';
import { renderWithProviders } from 'test/test-utils';

import { PickupPointCard } from './pickup-point-card';

const point: PickupPoint = {
  id: 'pp1',
  code: 'CFG-CRU',
  name: 'COMGAS Cruces',
  provinceName: 'Cienfuegos',
  municipalityName: 'Cruces',
  address: 'Calle Martí 12',
  directions: 'Frente al parque',
  phone: '+53 43 123 456',
  location: null,
  openingHours: [
    { weekDay: 'monday', opensAt: '08:00', closesAt: '16:00' },
    { weekDay: 'tuesday', opensAt: '08:00', closesAt: '16:00' },
    { weekDay: 'wednesday', opensAt: '08:00', closesAt: '16:00' },
    { weekDay: 'saturday', opensAt: '08:00', closesAt: '12:00' },
  ],
  productIds: [],
  soldOutProductIds: [],
  lastItems: {},
  backOnSale: {},
  isProvisional: false,
};

describe('PickupPointCard', () => {
  it('muestra lugar, dirección, horario agrupado en hora de Cuba y teléfono', () => {
    renderWithProviders(<PickupPointCard pickupPoint={point} />);

    expect(screen.getByRole('heading', { name: 'COMGAS Cruces' })).toBeInTheDocument();
    expect(screen.getByText('Cruces, Cienfuegos')).toBeInTheDocument();
    expect(screen.getByText('Frente al parque')).toBeInTheDocument();
    expect(screen.getByText('Lunes–miércoles, de 08:00 a 16:00')).toBeInTheDocument();
    expect(screen.getByText('Sábado, de 08:00 a 12:00')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+53 43 123 456' })).toHaveAttribute(
      'href',
      'tel:+5343123456',
    );
  });

  it('pide disculpas por lo agotado', () => {
    renderWithProviders(<PickupPointCard pickupPoint={point} soldOut={['Agotado aquí']} />);
    expect(screen.getByText('Agotado aquí')).toBeInTheDocument();
  });

  it('en inglés traduce los días y la indicación horaria', () => {
    renderWithProviders(<PickupPointCard pickupPoint={{ ...point, phone: null }} />, {
      language: 'en',
    });

    expect(screen.getByText('Monday–Wednesday, 08:00 to 16:00')).toBeInTheDocument();
    expect(screen.getByText('(Cuba time)')).toBeInTheDocument();
    expect(screen.queryByRole('link')).not.toBeInTheDocument();
  });
});
