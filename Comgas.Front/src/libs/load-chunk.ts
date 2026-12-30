const KEY = 'comgas.chunk-reload';

/** Ya se ha pedido la recarga: lo que falle hasta que llegue no cuenta. */
let isReloading = false;

/** Apunta que se va a recargar. `false` si ya se hizo antes y no sirvió, o si no se puede apuntar. */
const markReload = () => {
  try {
    if (sessionStorage.getItem(KEY)) {
      return false;
    }
    sessionStorage.setItem(KEY, '1');
    return true;
  } catch {
    return false;
  }
};

const clearReload = () => {
  try {
    sessionStorage.removeItem(KEY);
  } catch {
    // Sin almacenamiento no hay nada que borrar.
  }
};

/**
 * Descarga una parte de la web. Si falla (un corte de red, o una pestaña abierta desde
 * antes de publicar otra versión, cuyos ficheros ya no están), recarga la página una
 * sola vez: repetir el `import` no basta, porque el navegador recuerda el fallo y Vite
 * no vuelve a pedir el CSS. Si tras recargar vuelve a fallar, o no hay conexión, el
 * error sigue y se ve `LoadError`.
 */
export const loadChunk = async <Module>(
  load: () => Promise<Module>,
  reload: () => void = () => window.location.reload(),
): Promise<Module> => {
  try {
    const module = await load();
    if (!isReloading) {
      clearReload();
    }
    return module;
  } catch (error) {
    if (!isReloading) {
      if (!navigator.onLine || !markReload()) {
        throw error;
      }
      isReloading = true;
      reload();
    }
    // La página se está recargando: se queda cargando, sin enseñar el error.
    return new Promise<never>(() => {});
  }
};
