#!/usr/bin/env bash
# Non-Unity lint: formatting, file/type names, .meta presence, and folder layout.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root"

failures=0

fail() {
  echo "lint: $*" >&2
  failures=$((failures + 1))
}

is_vendor_path() {
  case "$1" in
    Assets/Plugins/*|Assets/ThirdParty/*|Assets/AssetStore/*|Assets/TextMesh\ Pro/*|Assets/Free\ Slash\ VFX/*)
      return 0
      ;;
    *)
      return 1
      ;;
  esac
}

echo "Checking forbidden top-level Assets folders..."
for dir in Assets/Prefabs Assets/Scripts Assets/Materials; do
  if [[ -d "$dir" ]]; then
    fail "Remove top-level $dir. Organize by architectural layer, then feature."
  fi
done

echo "Checking Unity .meta files..."
while IFS= read -r -d '' path; do
  if [[ "$path" == *.meta ]]; then
    asset="${path%.meta}"
    if [[ ! -e "$asset" ]]; then
      fail "Orphan meta file: $path"
    fi
    continue
  fi

  if [[ ! -e "${path}.meta" ]]; then
    fail "Missing meta file: ${path}.meta"
  fi
done < <(find Assets -mindepth 1 -print0)

echo "Checking C# file names against a declared type..."
while IFS= read -r -d '' file; do
  if is_vendor_path "$file"; then
    continue
  fi

  filename="$(basename "$file" .cs)"
  type_names="$(
    grep -E '^[[:space:]]*(public|internal|file)?[[:space:]]*((sealed|abstract|static|partial|readonly)[[:space:]]+)*(class|struct|interface|enum|record)[[:space:]]+' "$file" \
      | sed -E 's/.*[[:space:]](class|struct|interface|enum|record)[[:space:]]+(class[[:space:]]+)?([A-Za-z_][A-Za-z0-9_]*).*/\3/' \
      || true
  )"
  if [[ -z "$type_names" ]]; then
    case "$filename" in
      *AssemblyInfo)
        continue
        ;;
    esac
    fail "No primary type found in $file"
    continue
  fi

  if ! grep -qxF "$filename" <<< "$type_names"; then
    # This project keeps some tightly related types in one file.
    type_count="$(printf '%s\n' "$type_names" | grep -c . || true)"
    if [[ "$type_count" -le 1 ]]; then
      fail "$file declares $type_names"
    fi
  fi
done < <(find Assets -name '*.cs' -print0)

run_format() {
  local project_root="$1"
  (
    cd "$project_root"
    dotnet restore Tools/Lint/ActionPlatformerRoguelite.Lint.csproj --nologo
    if ! dotnet format Tools/Lint/ActionPlatformerRoguelite.Lint.csproj whitespace --verify-no-changes --verbosity minimal --no-restore; then
      dotnet format Tools/Lint/ActionPlatformerRoguelite.Lint.csproj whitespace --verify-no-changes --verbosity diagnostic --no-restore
      return 1
    fi
  )
}

echo "Checking C# whitespace with dotnet format..."
# Format LF copies so a Windows CRLF working tree matches the Linux CI checkout.
# Vendor code under Plugins, ThirdParty, and imported asset packs is not linted.
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/Tools/Lint"
cp .editorconfig "$tmp/.editorconfig"
cp Tools/Lint/ActionPlatformerRoguelite.Lint.csproj "$tmp/Tools/Lint/ActionPlatformerRoguelite.Lint.csproj"
while IFS= read -r -d '' file; do
  if is_vendor_path "$file"; then
    continue
  fi
  dest="$tmp/$file"
  mkdir -p "$(dirname "$dest")"
  sed 's/\r$//' "$file" > "$dest"
done < <(find Assets -name '*.cs' -print0)
run_format "$tmp"

if [[ "$failures" -ne 0 ]]; then
  echo "lint: $failures check(s) failed." >&2
  exit 1
fi

echo "lint: all checks passed."
