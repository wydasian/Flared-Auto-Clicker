<img src="public/favicon.svg" width="56" alt="">

# Flared V2 — Official Website

Static Next.js, TypeScript, Tailwind CSS and Motion site. Original code is MIT licensed. Third-party notices are in public/THIRD_PARTY.txt and public/Inter-LICENSE.txt.

## Develop

Install Node.js 24 and run these commands in this repository.

```sh
npm ci
npm run dev
```

## Verify

```sh
npm test
npm run build
npx playwright install chromium
npm run review
```

The last step serves out/ temporarily with Python 3 on loopback port 4173. Set CHROMIUM_PATH to an installed Chromium executable if needed. Tests use Playwright and axe. They check pages at 390 and 1440 CSS pixels. Production is static. The configuration supports Cloudflare Pages without a Node runtime, external font requests or a database.

## Release inputs

- NEXT_PUBLIC_FLARED_REPO takes the form OWNER/Flared-V2. Set it only after confirming the official public repository. NEXT_PUBLIC_SITE_REPO is the corresponding website repository.
- Blank configuration gives an honest pre-release state. With no public repository, an offline distribution may include a git archive of the desktop source at public/Flared-source.zip. Set NEXT_PUBLIC_BUNDLE=1 for that build only. Do not put executables in this repository.
- The client reads up to 100 published GitHub releases through the public API and caches responses for five minutes in session storage. It excludes drafts, distinguishes beta versions and limits file links to the configured repository and expected release names. GitHub digest metadata and SHA256SUMS.txt provide checksums. A missing digest is not treated as a valid hash. Offline and rate-limit failures show a GitHub fallback.
- Publish assets named FlaredSetup.exe, FlaredPortable.zip and SHA256SUMS.txt. The desktop updater also needs FlaredSetup.sig. Write notes with changes, fixes and breaking changes clearly separated. The site renders notes as plain text. No GitHub token is needed.
- When the Windows build is reviewed, put a genuine, scrubbed 1200×760 capture of the application at public/Flared.png and rebuild. The slot stays absent until then.

See DEPLOYMENT.md for Pages and PROGRESS.md for remaining verification.
