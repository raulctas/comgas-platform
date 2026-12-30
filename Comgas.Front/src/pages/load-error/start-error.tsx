import { CloudOff } from 'lucide-react';

import { Button } from 'components/button';

import styles from './load-error.module.css';

/** `LoadError` cuando lo que no llega son los textos: sin traducciones, va en los dos idiomas. */
const TEXTS = [
  {
    lang: 'es',
    title: 'No hemos podido cargar la página',
    text: 'Comprueba tu conexión a internet y vuelve a intentarlo.',
  },
  {
    lang: 'en',
    title: "We couldn't load the page",
    text: 'Check your internet connection and try again.',
  },
];
const RETRY_LABEL = 'Reintentar · Try again';

export const StartError = () => (
  <main className={styles.loadError}>
    <CloudOff aria-hidden="true" size={48} className={styles.icon} />
    {TEXTS.map(({ lang, title, text }, index) => {
      const Title = index === 0 ? 'h1' : 'h2';
      return (
        <div key={lang} lang={lang}>
          <Title>{title}</Title>
          <p className={styles.text}>{text}</p>
        </div>
      );
    })}
    <Button size="lg" onClick={() => window.location.reload()}>
      {RETRY_LABEL}
    </Button>
  </main>
);
