import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * Lleva la vista y el foco al primer aviso de un formulario largo: al pulsar el botón, del final,
 * puede quedar fuera de la pantalla. Se pone `formRef` en el formulario y se llama a
 * `goToFirstError` cuando no se puede seguir.
 */
export const useFirstError = () => {
  const formRef = useRef<HTMLFormElement>(null);
  const [attempts, setAttempts] = useState(0);
  const goToFirstError = useCallback(() => setAttempts((count) => count + 1), []);

  // En un efecto, con los avisos ya pintados.
  useEffect(() => {
    if (attempts === 0) return;
    const target = formRef.current?.querySelector<HTMLElement>(
      '[aria-invalid="true"], [role="alert"]',
    );
    target?.focus({ preventScroll: true });
    // Centrado: arriba lo taparía la cabecera fija.
    target?.scrollIntoView?.({ block: 'center' });
  }, [attempts]);

  return { formRef, goToFirstError };
};
