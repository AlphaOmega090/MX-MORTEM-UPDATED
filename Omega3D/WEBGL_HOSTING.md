# MX Mortem WebGL hosting

The WebGL build is large because the project streams its original voice, poster
and model data. The compressed data file is about **951 MiB** (the complete build is
about 0.94 GiB). Plan for that before uploading. Unity names the compressed files `.unityweb` (older builds may
use `.br`); the scripts below detect whichever this build emitted.

## Build

1. Open the project in Unity 6000.6.9f1.
2. **MX Mortem → Platform → Build WebGL**.
3. Output is `Builds/WebGL/` (`index.html` plus `Build/`).

`PlatformBuild.cs` turns on Unity's **decompression fallback** for the build and
uses **gzip** compression (Brotli compression of this 1.1 GB data file takes much
longer). That lets a plain static host serve the compressed `.unityweb` files
without adding a `Content-Encoding` header. Do not enable both fallback and
server-side compression headers for the same files; pick one path.

## Local check

```bash
python3 Omega3D/webgl_host.py
# http://127.0.0.1:8787/
```

The host serves raw compressed bytes (gzip in the current build), matching
GitHub Pages and itch.io. Use
`--root Builds/WebGL-GitHub` to test the split GitHub output. It binds only to
127.0.0.1.

## itch.io (recommended for the full build)

itch.io is the straightforward host for a single ~0.94 GiB build and supports
HTML5 uploads.

```bash
python3 Omega3D/prepare_webgl_host.py --itch
# Builds/MXMortem-WebGL-itch.zip
```

Create an HTML5 project on itch.io, upload the zip, set **This file will be
played in the browser**, and use `index.html` as the launch file. Test with a
fresh browser profile; the first load downloads the full data file.

The zip is close to itch.io's 1 GiB per-file allowance. If a future build grows,
upload the data as a separate file and load it from the page rather than trying
to squeeze it under the limit.

## GitHub Pages (split data, no Git LFS)

**A normal GitHub push will reject the ~951 MiB data file (`.br` or
`.unityweb`).** GitHub LFS is not served by GitHub Pages, so LFS does not solve
this. GitHub Pages also has a roughly 1 GiB published-site limit, which this
build nearly fills.

The supported path splits the data file into sub-100 MiB chunks and assembles
them in the browser:

```bash
python3 Omega3D/prepare_webgl_host.py --github
# Builds/WebGL-GitHub/
```

The generated `index.html` fetches `Build/data_chunks.json`, downloads each
chunk, concatenates them into a Blob, and gives that Blob to Unity. Unity's
loader still sees the compressed-content marker in the assembled bytes and uses the build's
decompression fallback. No custom server and no service worker are required.

Publish the generated folder (for example to a `docs/webgl` directory or a
`gh-pages` branch), enable Pages for that folder/branch, and open the Pages URL.
Test from the real Pages origin; a local file open is not a valid test because
`fetch()` of chunks needs HTTP.

Keep the generated folder out of the main build commit unless you intend to
publish it. The chunks are already compressed and add about 951 MiB to the repo.

### Why not a GitHub Release asset?

You can attach the single data file to a Release (2 GiB asset limit), but the
browser then needs cross-origin access from the Pages origin to the asset host.
That depends on host headers and is not guaranteed. The split-page path stays
same-origin and is the reproducible option.

## Controller and touch notes for the web build

- Chrome/Edge expose gamepads to the page after the first button press; the
  game does not need a click-to-connect screen. The page uses the same
  same-origin Blob assembly as the GitHub split path; it does not require a
  service worker.
- Touch uses the Input System touchscreen path with independent touch IDs. The
  browser must allow touch events; iOS Safari may require a user gesture before
  audio starts.
- Desktop keyboard/mouse behavior is unchanged; the gamepad focus layer only
  registers when a gamepad is connected.
