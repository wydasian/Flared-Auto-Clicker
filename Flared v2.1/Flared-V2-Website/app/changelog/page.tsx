import { ReleaseList } from "../ui";
export default function Log() {
  return (
    <div className="wrap content">
      <h1>Changelog</h1>
      <p>Release notes, changes and downloads from GitHub Releases.</p>
      <ReleaseList log />
    </div>
  );
}
