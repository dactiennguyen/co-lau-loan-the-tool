import { Faq, Pledge } from "@/components/FreePlay";
import { SiteHeader } from "@/components/SiteHeader";
import { ZaloInvite } from "@/components/ZaloInvite";
import { Bosses, Download, Features, Footer, Gameplay, Hero, Realms, World } from "@/components/Sections";

export default function Home() {
  return (
    <>
      <a href="#main" className="skip-link">
        Bỏ qua tới nội dung
      </a>
      <SiteHeader />
      <main id="main">
        <Hero />
        <World />
        <Realms />
        <Gameplay />
        <Bosses />
        <Features />
        <Pledge />
        <Faq />
        <Download />
      </main>
      <Footer />
      <ZaloInvite />
    </>
  );
}
