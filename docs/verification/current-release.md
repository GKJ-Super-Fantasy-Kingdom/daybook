# Current release

- Status — Local package verified.
- Package — Daybook 0.4.6
- Game — Super Fantasy Kingdom 0.8.071
- ZIP filename — Daybook-0.4.6.zip
- ZIP SHA-256 — feb6b29016e266a11ebeae8c9eb6185e784544538e0606bd02bad5bcb7125d76
- DLL SHA-256 — 0880b72293f4c799830b5c9258b337f4b21a73c78eb5e8a1b28f2418e54ce8a3
- Verified on — 2026-12-01
- Evidence scope — Installed game checks, package verification and managed-code equivalence with the live-tested candidate.

## Build and package inputs

- [Build project](../../Daybook.csproj), [package recipe](../../package.py), [manifest](../../thunderstore/manifest.json), [player guide](../../thunderstore/README.md), and [icon](../../thunderstore/icon.png).
- Source revision dca34f8370000fe5f8b5d28e164991a312c38e6f. The package was built from an isolated clean revision against Steam build 27039786 and the BepInEx 5 loader.

## Verification

- Checked manifest, plugin name and version, archive member inventory, icon, README and license bytes.
- Compared the release DLL with the candidate. Managed signatures, method bodies, exception handlers, dependency references, and embedded resources matched after allowing for version metadata.
- The prior-version DLL loaded in the combined Human and Undead gameplay and Continue checks.
