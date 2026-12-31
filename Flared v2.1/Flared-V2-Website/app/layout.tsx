import "./style.css";
import { Header, Footer, Feed } from "./ui";
export const metadata = {
  title: "Flared V2 — Official Website",
  description:
    "Open-source click automation and system diagnostics for Windows 11 x64.",
  icons: { icon: "/favicon.svg" },
};
export default function Layout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>
        <a className="skip" href="#main">
          Skip navigation
        </a>
        <Feed>
          <Header />
          <main id="main">{children}</main>
          <Footer />
        </Feed>
      </body>
    </html>
  );
}
