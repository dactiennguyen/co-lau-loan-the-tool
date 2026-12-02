import { SiteHeader } from "@/components/SiteHeader";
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
        <Download />
      </main>
      <Footer />
    </>
  );
}
