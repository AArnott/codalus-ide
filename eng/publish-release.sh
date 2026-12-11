#!/usr/bin/env bash
# Publishes a GitHub release from the packages the workflows' build jobs uploaded (M31, ADR 0028): every platform's
# installers and Velopack update files, one SHA256SUMS.txt, the winget manifests (stable), and notes generated from the
# commits since the previous release of the same kind. Nightlies are prereleases; a stable release becomes the latest.
# Usage: eng/publish-release.sh stable|nightly <version> <commit> <downloaded artifacts folder>
# Needs: gh (GH_TOKEN), the .NET SDK, zip. Prints tag=<tag> to $GITHUB_OUTPUT when it is set.
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
kind="${1:?usage: eng/publish-release.sh stable|nightly <version> <commit> <artifacts>}"
version="${2:?}" ref="${3:?}" downloaded="${4:?}"
tag="v$version"
work="$(mktemp -d)"
assets="$work/assets"
mkdir -p "$assets"

# Every platform's files in one folder: the names carry the platform (or the channel) and don't collide.
# components.jsonl is the components job's index for the packages (ADR 0119), already inside each package.
find "$downloaded" -type f ! -path '*/winget-*' ! -name 'SHA256SUMS-*' ! -name '*.jsonl' -exec cp {} "$assets/" \;
cat "$downloaded"/*/SHA256SUMS-*.txt | sort -k2 > "$assets/SHA256SUMS.txt"
# winget: one installer manifest with every Windows architecture's Setup.exe (eng/package.sh writes one folder
# per RID). Locale and version manifests are the same across them; the Installers list is the union.
if [ "$kind" = stable ] && mapfile -t winget_dirs < <(ls -d "$downloaded"/*/winget-* 2> /dev/null) && [ "${#winget_dirs[@]}" -gt 0 ]; then
  winget="$work/winget"
  mkdir -p "$winget"
  cp "${winget_dirs[0]}"/*.yaml "$winget/"
  if [ "${#winget_dirs[@]}" -gt 1 ]; then
    python3 - "$winget/Codalus.Codalus.installer.yaml" "${winget_dirs[@]}" <<'PY'
import pathlib, re, sys
out = pathlib.Path(sys.argv[1])
installers = []
header = footer = None
for folder in sys.argv[2:]:
    text = pathlib.Path(folder, "Codalus.Codalus.installer.yaml").read_text(encoding="utf-8")
    before, _, rest = text.partition("Installers:\n")
    body, _, tail = rest.partition("ManifestType:")
    if header is None:
        header = before + "Installers:\n"
        footer = "ManifestType:" + tail
    for block in re.split(r"(?=\n  - Architecture:)", "\n" + body):
        block = block.strip("\n")
        if block.startswith("  - Architecture:"):
            installers.append(block if block.endswith("\n") else block + "\n")
# x64 first, then arm64, then anything else: winget picks the matching Architecture.
order = {"x64": 0, "arm64": 1}
def key(block):
    m = re.search(r"Architecture:\s*(\S+)", block)
    return (order.get(m.group(1), 99), m.group(1) if m else "")
seen = set()
ordered = []
for block in sorted(installers, key=key):
    arch = re.search(r"Architecture:\s*(\S+)", block).group(1)
    if arch in seen:
        continue
    seen.add(arch)
    ordered.append(block)
out.write_text(header + "".join(ordered) + footer, encoding="utf-8")
PY
  fi
  (cd "$winget" && zip -q "$assets/winget-manifests-$version.zip" ./*.yaml)
fi
# The AUR package (PKGBUILD and .SRCINFO) of a stable release with both Linux builds: pipeline.yml pushes it to the
# AUR, and Arch users can build it from the release page meanwhile.
if [ "$kind" = stable ] && [ -f "$assets/codalus-$version-linux-x64.tar.gz" ] && [ -f "$assets/codalus-$version-linux-arm64.tar.gz" ]; then
  bash "$repo/eng/aur.sh" "$version" "$assets" "$work/aur"
  (cd "$work/aur" && zip -q "$assets/aur-codalus-bin-$version.zip" PKGBUILD .SRCINFO)
fi

dotnet run --project "$repo/eng/Codalus.Release" -- notes "$kind" "$version" --repo "${GITHUB_REPOSITORY:-codalus-dev/codalus-ide}" --to "$ref" > "$work/notes.md"
# The workflow tagged the commit when it started (see pipeline.yml): the release goes on that tag.
flags=(--verify-tag --title "Codalus IDE $version" --notes-file "$work/notes.md")
if [ "$kind" = nightly ]; then flags+=(--prerelease); else flags+=(--latest); fi

echo "== Publishing $tag ($kind) from $ref with $(find "$assets" -type f | wc -l) assets"
gh release create "$tag" "${flags[@]}" "$assets"/*
echo "tag=$tag" >> "${GITHUB_OUTPUT:-/dev/null}"
