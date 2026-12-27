import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders as show } from 'test/test-utils';

import {
  Badge,
  PanelCount,
  PanelEmpty,
  PanelFilters,
  PanelItem,
  PanelLog,
  PanelPage,
  PanelSection,
  PanelStat,
  PanelStats,
} from '.';

describe('piezas de las páginas de la cuenta', () => {
  it('una página lleva título, estado, explicación, botón y vuelta al listado', async () => {
    const { container } = show(
      <PanelPage
        title="Contrato 1"
        lead="Qué se hace aquí."
        badges={<Badge tone="success">Activo</Badge>}
        action={<button type="button">Añadir</button>}
        back={{ to: '/lista', label: 'Volver' }}
      >
        <PanelCount>2 clientes</PanelCount>
        <ul>
          <PanelItem title="Ana" details="Un dato" aside="Activo">
            <button type="button">Editar</button>
          </PanelItem>
        </ul>
        <PanelSection title="Cambios">
          <PanelLog
            entries={[
              { id: '1', at: '2026-12-22T14:00:00Z', author: 'Ismelys', text: 'Suspendido' },
              { id: '2', at: '2026-12-21T14:00:00Z', text: 'Creado' },
            ]}
          />
        </PanelSection>
      </PanelPage>,
    );

    expect(screen.getByRole('heading', { level: 1, name: 'Contrato 1' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Volver' })).toHaveAttribute('href', '/lista');
    expect(screen.getByRole('status')).toHaveTextContent('2 clientes');
    expect(screen.getByRole('heading', { level: 2, name: 'Ana' })).toBeInTheDocument();
    const [first, second] = within(screen.getByRole('region', { name: 'Cambios' })).getAllByRole(
      'listitem',
    );
    expect(first).toHaveTextContent(/^Suspendido22 dic 2026.* · Ismelys$/);
    expect(second).not.toHaveTextContent('·');
    expect(await axe(container)).toHaveNoViolations();
  });

  it('el buscador quita los espacios de los lados y se puede ir sin buscador', async () => {
    const user = userEvent.setup();
    const onSearch = vi.fn();
    const { unmount } = show(
      <PanelFilters search={{ label: 'Buscar', value: 'ana', maxLength: 20, onSearch }} />,
    );
    const field = screen.getByRole('searchbox', { name: 'Buscar' });
    expect(field).toHaveValue('ana');
    await user.type(field, ' pérez ');
    await user.click(screen.getByRole('button', { name: 'Buscar' }));
    expect(onSearch).toHaveBeenCalledWith('ana pérez');
    unmount();

    show(<PanelFilters>Listas</PanelFilters>);
    expect(screen.queryByRole('search')).not.toBeInTheDocument();
    expect(screen.getByText('Listas')).toBeInTheDocument();
  });

  it('sin resultados, ofrece quitar los filtros solo si los hay', async () => {
    const user = userEvent.setup();
    const onClear = vi.fn();
    const { unmount } = show(<PanelEmpty icon="x" title="Todavía no hay clientes." />);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    unmount();

    show(<PanelEmpty icon="x" title="No hay clientes con esos filtros." onClear={onClear} />);
    await user.click(screen.getByRole('button', { name: 'Quitar los filtros' }));
    expect(onClear).toHaveBeenCalled();
  });

  it('una cifra enlaza a su listado si lo tiene', () => {
    show(
      <PanelStats isPair>
        <PanelStat label="Sin recoger" value={3} to="/pedidos" isProblem />
        <PanelStat label="Importe" value="20 US$" detail="4 pedidos" />
      </PanelStats>,
    );
    expect(screen.getByRole('link', { name: 'Sin recoger 3' })).toHaveAttribute('href', '/pedidos');
    expect(screen.getByText('4 pedidos')).toBeInTheDocument();
    expect(screen.getAllByRole('link')).toHaveLength(1);
  });
});
