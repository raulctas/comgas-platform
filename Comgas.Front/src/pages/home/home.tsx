import { usePageTitle } from 'hooks/use-page-title';

import { ClosingSection } from './closing-section';
import { DeliveryCounter } from './delivery-counter';
import { HeroSection } from './hero-section';
import { HowItWorksSection } from './how-it-works-section';
import { PickupFinderSection } from './pickup-finder-section';
import { ServicesSection } from './services-section';
import { WhoIsWhoSection } from './who-is-who-section';

/** Portada (Definición general, Portada): lleva a contratar o a comprar. */
export const Home = () => {
  usePageTitle();

  return (
    <>
      <HeroSection />
      <DeliveryCounter />
      <ServicesSection />
      <HowItWorksSection />
      <PickupFinderSection />
      <WhoIsWhoSection />
      <ClosingSection />
    </>
  );
};
