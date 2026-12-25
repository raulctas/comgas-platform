import { usePageTitle } from 'hooks/use-page-title';

import { ClosingSection } from './closing-section';
import { HeroSection } from './hero-section';
import { HowItWorksSection } from './how-it-works-section';
import { PickupFinderSection } from './pickup-finder-section';
import { ServicesSection } from './services-section';

/** Portada (Definición general, Portada): lleva a comprar. */
export const Home = () => {
  usePageTitle();

  return (
    <>
      <HeroSection />
      <ServicesSection />
      <HowItWorksSection />
      <PickupFinderSection />
      <ClosingSection />
    </>
  );
};
