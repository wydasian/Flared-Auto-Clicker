export const repository = process.env.NEXT_PUBLIC_FLARED_REPO || "";
export const source = /^[\w-]+\/[\w.-]+$/.test(repository)
  ? "https://github.com/" + repository
  : "";
export function releases(data, repo) {
  if (!Array.isArray(data)) throw Error("Invalid GitHub response");
  const base = "https://github.com/" + repo + "/releases/download/";
  return data
    .filter(
      (r) =>
        r &&
        !r.draft &&
        typeof r.tag_name === "string" &&
        Array.isArray(r.assets) &&
        Number.isFinite(Date.parse(r.published_at)),
    )
    .map((r) => ({
      tag: String(r.tag_name),
      beta: !!r.prerelease,
      date: new Date(r.published_at).toISOString().slice(0, 10),
      notes: String(r.body || ""),
      files: r.assets
        .filter(
          (a) =>
            [
              "FlaredSetup.exe",
              "FlaredPortable.zip",
              "SHA256SUMS.txt",
            ].includes(a.name) &&
            a.browser_download_url ===
              base + encodeURIComponent(r.tag_name) + "/" + a.name,
        )
        .map((a) => ({
          name: String(a.name),
          url: String(a.browser_download_url),
          size: Number(a.size),
          hash: /^sha256:[a-f0-9]{64}$/i.test(a.digest)
            ? a.digest.slice(7)
            : "",
        })),
    }))
    .sort((a, b) => b.date.localeCompare(a.date));
}
