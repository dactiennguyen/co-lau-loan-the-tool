import { NoticeModal } from "@/components/NoticeModal";
import { Faq } from "@/components/Notes";
import { SiteNav } from "@/components/SiteNav";
import { Clans, Download, Features, Footer, GetBar, Hero, Intro, Realms } from "@/components/Sections";

export default function Home() {
  return (
    <>
      <a href="#main" className="skip-link">
        Bỏ qua tới nội dung
      </a>
      <SiteNav home />
      <main id="main">
        <Hero />
        <GetBar />
        <Intro />
        <Clans />
        <Realms />
        <Features />
        <Faq />
        <Download />
      </main>
      <Footer />
      <NoticeModal />
    </>
  );
}
