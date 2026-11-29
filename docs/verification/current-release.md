# Current release

- Status — Public release verified.
- Package — `GKJ-Daybook 0.4.5`
- Game — Super Fantasy Kingdom `0.8.069` and `0.8.070` (offline checks).
- ZIP filename — `Daybook-0.4.5.zip`
- Approved test ZIP SHA-256 — `ccd9d0c9a8a03934b3db1e42df464a4c6069675dd187184edae24795986675fc`
- Public ZIP SHA-256 — `52253d7866f274034353f2d062a13eb519d9cf4ea7709503e118cddd8d69944d`
- DLL SHA-256 — `f5c1877fc97d1a6e98a2c85bca1855a1196242edd129adf118903d64d870f7f4`
- Verified on — `2026-11-29`

## Build and package inputs

- C# project and checks. [Daybook.csproj](../../Daybook.csproj) · [tests](../../tests)
- Package manifest, icon, and recipe. [thunderstore/manifest.json](../../thunderstore/manifest.json) · [thunderstore/icon.png](../../thunderstore/icon.png) · [package.py](../../package.py)
- Packaged README source. [thunderstore/README.md](../../thunderstore/README.md)
- Approved screenshots. [docs/screenshots](../../docs/screenshots)
- Working source license. [LICENSE](../../LICENSE)
- Existing release and test receipts. [docs/store-listing-verification.md](../../docs/store-listing-verification.md)

## Verification

- Thunderstore showed `GKJ-Daybook-0.4.5` as the active version under Super Fantasy Kingdom → Mods. The public download matches the release ZIP byte for byte. [Listing](https://thunderstore.io/c/super-fantasy-kingdom/p/GKJ/Daybook/) · [Exact download](https://thunderstore.io/package/download/GKJ/Daybook/0.4.5/)
- The public icon matches the packaged PNG. SHA-256 `82543b0ca22148e3791de9134cdacd2b3ffc8309ac521e9f25514e84abc8dc2e`.
- The public Details displayed the config defaults, all five headings, the expected companion links, and both 1920 × 1080 screenshot images.
- GitHub tag `v0.4.5` resolves to `f3625fcc278d271291e0a5a367e23768433aafde`, with both README files and approved screenshots present. [Source tag](https://github.com/GKJ-Super-Fantasy-Kingdom/daybook/tree/v0.4.5)
- The release ZIP replaces only the test ZIP's `README.md`. The DLL rebuilt from the release source matches the approved DLL byte for byte. The manifest, icon, changelog, license, and package member list were also verified.
- Embedded Mono checks exercised compiled config defaults, legacy `ShowOverlay = false`, display modes, filters, high-contrast values, resource accounting, and native checkpoint hooks. Standalone journal checks covered restart, rollback, history, and isolation.
- The two approved gameplay images come from [0.4.4](https://github.com/GKJ-Super-Fantasy-Kingdom/daybook/tree/v0.4.4/docs/screenshots/current) and show the default ledger layout retained in 0.4.5.

## Previous Public Release

- `0.4.4` was verified in Super Fantasy Kingdom → Mods. [Thunderstore listing](https://thunderstore.io/c/super-fantasy-kingdom/p/GKJ/Daybook/) · [Source tag](https://github.com/GKJ-Super-Fantasy-Kingdom/daybook/tree/v0.4.4)
- Public ZIP SHA-256 `f3ded6273749103cd418dade3da4ddc05113a21cff99630bb425820f70c61fa2`.
- Packaged DLL SHA-256 `6e967acd4def9dff17d47a2dc61e0e0d608be72750c045d82483b4c41376585a`.
