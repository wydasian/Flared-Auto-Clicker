import { test } from "node:test";
import assert from "node:assert/strict";
import { releases } from "../app/releases.mjs";
const repo = "team/app";
const url = "https://github.com/team/app/releases/download/v1/FlaredSetup.exe";
const item = {
  tag_name: "v1",
  published_at: "2026-01-01",
  assets: [{ name: "FlaredSetup.exe", browser_download_url: url, size: 100 }],
};
test("official download only", () => {
  assert.equal(releases([item], repo)[0].files[0].url, url);
  assert.equal(releases([item], "different/app")[0].files.length, 0);
});
test("drafts, beta and errors", () => {
  assert.equal(releases([{ ...item, draft: true }], repo).length, 0);
  assert.ok(releases([{ ...item, prerelease: true }], repo)[0].beta);
  assert.throws(() => releases({}, repo));
});
