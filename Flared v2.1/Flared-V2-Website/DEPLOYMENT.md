# Cloudflare Pages deployment

These instructions have not been executed against a Cloudflare account. Publication requires explicit authorization.

1. Confirm the GitHub organization and create the two public repositories. Inspect the files, license notices and Git history, then publish the local main branches only after approval. Enable issue templates and private vulnerability reporting.
2. In Cloudflare Workers & Pages choose Create → Pages → Connect to Git. Use the Pages static-site flow, not a Workers runtime. Grant access to the website repository. Select main and leave the root at the repository root.
3. Request the project name flaredautoclicker. Confirm availability in the Cloudflare dashboard. Use the assigned pages.dev hostname. No domain registration is required.
4. Select a static build with no adapter. Set build command to npm run build and output folder to out. The build system installs from package-lock.json. Set NODE_VERSION to 24 and NEXT_TELEMETRY_DISABLED to 1. The checked-in wrangler.toml mirrors the output folder for Pages tooling.
5. Set NEXT_PUBLIC_FLARED_REPO and NEXT_PUBLIC_SITE_REPO as documented in README.md for production and previews. Do not supply signing credentials or GitHub tokens. Leave NEXT_PUBLIC_BUNDLE unset in hosted builds. These variables are public, embedded at build time. Changing them requires a rebuild.
6. Review a preview deployment. Test /, /features/, /download/, /changelog/ and /documentation/ directly and through mobile navigation. Check reduced motion, keyboard focus, links, asset origins, headers and no-release/API-error behavior. Confirm an official stable and beta tag with real artifacts, sizes, SHA-256 digests and notes before promoting. Check the assigned HTTPS hostname and production branch after approval.
7. Use Pages deployment history to roll back a bad website build. Withdraw a bad release through GitHub separately. Published releases refresh at the next uncached browser load. No site rebuild is needed for routine releases.

Static Pages, public GitHub metadata and GitHub Releases avoid paid hosting infrastructure within each provider's current free limits. Verify current quotas before enabling additional features. No paid service or domain is required.
