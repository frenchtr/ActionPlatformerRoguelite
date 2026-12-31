#!/usr/bin/env bash
# Non-Unity lint: formatting, file/type names, .meta presence, and folder layout.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root"

report="${LINT_REPORT:-lint-report.md}"
report_tmp="$(mktemp -d)"
format_tmp="$(mktemp -d)"
trap 'rm -rf "$report_tmp" "$format_tmp"' EXIT

for rule in folders meta names format; do
  : > "$report_tmp/$rule.violations"
done

failures=0

fail() {
  echo "lint: $*" >&2
  failures=$((failures + 1))
}

report_violation() {
  local rule="$1"
  local message="$2"
  local location="${3:-}"
  local code="${4:-}"

  fail "$message"
  {
    printf -- '- '
    if [[ -n "$location" ]]; then
      printf '`%s` — ' "$location"
    fi
    printf '%s\n' "$message"
    if [[ -n "$code" ]]; then
      printf '  ```csharp\n'
      printf '  %s\n' "$code"
      printf '  ```\n'
    fi
  } >> "$report_tmp/$rule.violations"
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
    report_violation "folders" "Remove top-level $dir. Organize by architectural layer, then feature." "$dir"
  fi
done

echo "Checking Unity .meta files..."
while IFS= read -r -d '' path; do
  if [[ "$path" == *.meta ]]; then
    asset="${path%.meta}"
    if [[ ! -e "$asset" ]]; then
      report_violation "meta" "Orphan meta file: $path" "$path"
    fi
    continue
  fi

  if [[ ! -e "${path}.meta" ]]; then
    report_violation "meta" "Missing meta file: ${path}.meta" "${path}.meta"
  fi
done < <(find Assets -mindepth 1 -print0)

echo "Checking C# file names against a declared type..."
while IFS= read -r -d '' file; do
  filename="$(basename "$file" .cs)"
  declarations="$(
    grep -nE '^[[:space:]]*(public|internal|file)?[[:space:]]*((sealed|abstract|static|partial|readonly)[[:space:]]+)*(class|struct|interface|enum|record)[[:space:]]+' "$file" \
      || true
  )"
  type_names="$(
    printf '%s\n' "$declarations" \
      | sed -E 's/.*[[:space:]](class|struct|interface|enum|record)[[:space:]]+(class[[:space:]]+)?([A-Za-z_][A-Za-z0-9_]*).*/\3/' \
      || true
  )"
  if [[ -z "$type_names" ]]; then
    case "$filename" in
      *AssemblyInfo)
        continue
        ;;
    esac
    report_violation "names" "No primary type found in $file" "$file"
    continue
  fi

  if ! grep -qxF "$filename" <<< "$type_names"; then
    # This project keeps some tightly related types in one file.
    type_count="$(printf '%s\n' "$type_names" | grep -c . || true)"
    if [[ "$type_count" -le 1 ]]; then
      first_declaration="$(printf '%s\n' "$declarations" | head -n 1)"
      line_no="${first_declaration%%:*}"
      code_line="${first_declaration#*:}"
      code_line="${code_line%$'\r'}"
      report_violation "names" "$file declares $type_names" "$file:$line_no" "$code_line"
    fi
  fi
done < <(find Assets -name '*.cs' -print0 | while IFS= read -r -d '' file; do
  if is_vendor_path "$file"; then
    continue
  fi
  printf '%s\0' "$file"
done)

run_format() {
  local project_root="$1"
  (
    cd "$project_root"
    dotnet restore Tools/Lint/ActionPlatformerRoguelite.Lint.csproj --nologo
    dotnet format Tools/Lint/ActionPlatformerRoguelite.Lint.csproj whitespace --verify-no-changes --verbosity minimal --no-restore
  )
}

echo "Checking C# whitespace with dotnet format..."
# Format LF copies so a Windows CRLF working tree matches the Linux CI checkout.
# Vendor code under Plugins, ThirdParty, and imported asset packs is not linted.
mkdir -p "$format_tmp/Tools/Lint"
cp .editorconfig "$format_tmp/.editorconfig"
cp Tools/Lint/ActionPlatformerRoguelite.Lint.csproj "$format_tmp/Tools/Lint/ActionPlatformerRoguelite.Lint.csproj"
while IFS= read -r -d '' file; do
  if is_vendor_path "$file"; then
    continue
  fi
  dest="$format_tmp/$file"
  mkdir -p "$(dirname "$dest")"
  sed 's/\r$//' "$file" > "$dest"
done < <(find Assets -name '*.cs' -print0)

format_log="$report_tmp/format.log"
set +e
run_format "$format_tmp" > "$format_log" 2>&1
format_rc=$?
set -e

if [[ "$format_rc" -ne 0 ]]; then
  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"
    if [[ "$line" =~ ^(.+)\(([0-9]+),([0-9]+)\):\ error\ [A-Za-z]+:\ (.+)\ \[.*\]$ ]]; then
      raw_path="${BASH_REMATCH[1]}"
      line_no="${BASH_REMATCH[2]}"
      column_no="${BASH_REMATCH[3]}"
      message="${BASH_REMATCH[4]}"
      normalized="$(printf '%s' "$raw_path" | tr '\' '/')"
      if [[ "$normalized" == *Assets/* ]]; then
        relative="Assets/${normalized#*Assets/}"
      else
        relative="$normalized"
      fi
      code_line=""
      if [[ -f "$relative" ]]; then
        code_line="$(sed -n "${line_no}p" "$relative" | sed 's/\r$//')"
      fi
      report_violation "format" "$message" "$relative:$line_no:$column_no" "$code_line"
    fi
  done < "$format_log"

  if [[ ! -s "$report_tmp/format.violations" ]]; then
    summary="$(tail -n 20 "$format_log" | tr -d '\r' | tr '\n' ' ')"
    report_violation "format" "dotnet format failed: $summary" "dotnet format"
  fi
  cat "$format_log" >&2
fi

rule_ids=(folders meta names format)
rule_titles=(
  "Forbidden top-level Assets folders"
  "Unity .meta files"
  "C# file names against declared type"
  "C# whitespace with dotnet format"
)

count_violations() {
  grep -c '^- ' "$report_tmp/$1.violations" 2>/dev/null || true
}

overall_status="PASS"
if [[ "$failures" -ne 0 ]]; then
  overall_status="FAIL"
fi

{
  printf '# Lint Report\n\n'
  printf 'Generated: %s\n\n' "$(date -u +'%Y-%m-%dT%H:%M:%SZ')"
  printf 'Overall status: **%s**\n\n' "$overall_status"
  printf '| Rule | Status | Violations |\n'
  printf '| --- | --- | --- |\n'
  for index in "${!rule_ids[@]}"; do
    count="$(count_violations "${rule_ids[$index]}")"
    status="PASS"
    if [[ "$count" -gt 0 ]]; then
      status="FAIL"
    fi
    printf '| %s | %s | %s |\n' "${rule_titles[$index]}" "$status" "$count"
  done
  for index in "${!rule_ids[@]}"; do
    rule_id="${rule_ids[$index]}"
    count="$(count_violations "$rule_id")"
    printf '\n## %s\n\n' "${rule_titles[$index]}"
    if [[ "$count" -gt 0 ]]; then
      printf 'Status: **FAIL**\n\n'
      cat "$report_tmp/$rule_id.violations"
    else
      printf 'Status: **PASS**\n\nNo violations.\n'
    fi
  done
} > "$report"

echo "lint: report written to $report"

# Show the report on the GitHub Actions run page when running in CI.
if [[ -n "${GITHUB_STEP_SUMMARY:-}" ]]; then
  cat "$report" >> "$GITHUB_STEP_SUMMARY"
fi

if [[ "$failures" -ne 0 ]]; then
  echo "lint: $failures check(s) failed." >&2
  exit 1
fi

echo "lint: all checks passed."
