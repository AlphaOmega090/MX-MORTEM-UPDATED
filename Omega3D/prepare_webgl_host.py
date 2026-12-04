#!/usr/bin/env python3
"""Prepare a Unity WebGL build for static hosts.

GitHub Pages rejects any single file over 100 MiB. MX Mortem's compressed data
file is ~951 MiB, so the GitHub output splits it into sub-100 MiB chunks and the
page assembles them into an in-memory Blob before starting Unity. Git LFS is not
served by Pages; do not use it for this.

  python3 Omega3D/prepare_webgl_host.py --github
      -> Builds/WebGL-GitHub (index.html + Build chunks + TemplateData)
  python3 Omega3D/prepare_webgl_host.py --itch
      -> Builds/MXMortem-WebGL-itch.zip (normal build, no splitting)

Then:
  python3 Omega3D/webgl_host.py --root Builds/WebGL-GitHub
"""
import argparse
import json
import shutil
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
BUILD = ROOT / "Builds" / "WebGL"
GITHUB = ROOT / "Builds" / "WebGL-GitHub"
ITCH_ZIP = ROOT / "Builds" / "MXMortem-WebGL-itch.zip"
TEMPLATE = Path(__file__).resolve().with_name("webgl_github.html")
CHUNK_MB = 90
DATA_NAMES = ("WebGL.data.br", "WebGL.data.unityweb", "WebGL.data.gz", "WebGL.data")


def find_build_file(names) -> Path:
    for name in names:
        path = BUILD / "Build" / name
        if path.is_file():
            return path
    raise SystemExit("Could not find any of %s under %s; build WebGL first." % (names, BUILD / "Build"))


def copy_tree_without_data(src: Path, dst: Path, data_name: str) -> None:
    for path in src.rglob("*"):
        rel = path.relative_to(src)
        target = dst / rel
        if path.is_dir():
            target.mkdir(parents=True, exist_ok=True)
        elif path.name != data_name:
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(path, target)


def github_host(chunk_mb: int) -> None:
    data = find_build_file(DATA_NAMES)
    framework = find_build_file(("WebGL.framework.js.br", "WebGL.framework.js.unityweb",
                                 "WebGL.framework.js.gz", "WebGL.framework.js"))
    code = find_build_file(("WebGL.wasm.br", "WebGL.wasm.unityweb", "WebGL.wasm.gz", "WebGL.wasm"))
    if GITHUB.exists():
        shutil.rmtree(GITHUB)
    copy_tree_without_data(BUILD, GITHUB, data.name)
    shutil.copy2(TEMPLATE, GITHUB / "index.html")

    chunk_size = chunk_mb * 1024 * 1024
    chunks = []
    with data.open("rb") as f:
        index = 0
        while True:
            block = f.read(chunk_size)
            if not block:
                break
            name = "WebGL.data.part-%03d" % index
            (GITHUB / "Build" / name).write_bytes(block)
            chunks.append(name)
            index += 1
    if len(chunks) == 0:
        raise SystemExit("Data file was empty.")
    manifest = {
        "chunks": chunks,
        "size": data.stat().st_size,
        "chunkSize": chunk_size,
        "framework": framework.name,
        "code": code.name,
    }
    (GITHUB / "Build" / "data_chunks.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print("GitHub Pages output:", GITHUB)
    print("  data=" + data.name + ", framework=" + framework.name + ", code=" + code.name)
    print("  %d chunks, largest %.1f MiB, total %.1f MiB" % (
        len(chunks), chunk_size / (1024 * 1024), data.stat().st_size / (1024 * 1024)))
    print("  Local test: python3 Omega3D/webgl_host.py --root", GITHUB.relative_to(ROOT))


def itch_zip() -> None:
    index = BUILD / "index.html"
    if not index.is_file():
        raise SystemExit("Missing " + str(index) + "; build WebGL first.")
    ITCH_ZIP.parent.mkdir(parents=True, exist_ok=True)
    if ITCH_ZIP.exists():
        ITCH_ZIP.unlink()
    with zipfile.ZipFile(ITCH_ZIP, "w", zipfile.ZIP_DEFLATED, allowZip64=True) as z:
        for path in BUILD.rglob("*"):
            if path.is_file():
                z.write(path, path.relative_to(BUILD).as_posix())
    print("itch.io zip:", ITCH_ZIP)
    print("  %.1f MiB; upload the zip to an HTML5 project and set index.html." % (
        ITCH_ZIP.stat().st_size / (1024 * 1024)))


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--github", action="store_true", help="make Builds/WebGL-GitHub")
    ap.add_argument("--itch", action="store_true", help="make Builds/MXMortem-WebGL-itch.zip")
    ap.add_argument("--chunk-mb", type=int, default=CHUNK_MB)
    args = ap.parse_args()
    if not args.github and not args.itch:
        ap.error("choose --github, --itch, or both")
    if args.chunk_mb >= 100:
        ap.error("--chunk-mb must stay below GitHub's 100 MiB file limit")
    if args.github:
        github_host(args.chunk_mb)
    if args.itch:
        itch_zip()


if __name__ == "__main__":
    main()
