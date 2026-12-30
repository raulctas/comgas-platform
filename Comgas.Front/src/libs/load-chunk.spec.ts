/** Cada prueba, con el módulo recién cargado, como tras abrir la página. */
const openPage = async () => {
  vi.resetModules();
  return (await import('./load-chunk')).loadChunk;
};

const failure = new Error('Unable to preload CSS for /assets/about-us.css');
const fail = () => Promise.reject(failure);

describe('loadChunk', () => {
  beforeEach(() => sessionStorage.clear());

  it('devuelve el módulo si se descarga', async () => {
    const loadChunk = await openPage();
    const reload = vi.fn();

    await expect(loadChunk(() => Promise.resolve('módulo'), reload)).resolves.toBe('módulo');
    expect(reload).not.toHaveBeenCalled();
  });

  it('si falla recarga una vez, y si vuelve a fallar deja pasar el error', async () => {
    const reload = vi.fn();

    const first = await openPage();
    void first(fail, reload);
    void first(fail, reload);
    await vi.waitFor(() => expect(reload).toHaveBeenCalledTimes(1));

    const second = await openPage();
    await expect(second(fail, reload)).rejects.toBe(failure);
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('tras una descarga buena, otro fallo vuelve a recargar', async () => {
    const reload = vi.fn();

    void (await openPage())(fail, reload);
    await vi.waitFor(() => expect(reload).toHaveBeenCalledTimes(1));

    const loadChunk = await openPage();
    await loadChunk(() => Promise.resolve('módulo'), reload);
    void loadChunk(fail, reload);
    await vi.waitFor(() => expect(reload).toHaveBeenCalledTimes(2));
  });

  it('sin conexión no recarga', async () => {
    vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false);
    const reload = vi.fn();

    await expect((await openPage())(fail, reload)).rejects.toBe(failure);
    expect(reload).not.toHaveBeenCalled();
  });
});
