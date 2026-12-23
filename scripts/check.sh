#!/usr/bin/env bash
# Builds the solution and runs the tests, printing only what needs attention.
# Success is one line. A failure prints the warnings and errors, or the failing tests with their messages.
#
#   scripts/check.sh                     build + all tests
#   scripts/check.sh BoardTests          build + the tests in one class
#   scripts/check.sh Boards              build + the tests in one folder of src/Weft.Core.Tests (a namespace)
#   scripts/check.sh --build             build only
set -uo pipefail
cd "$(dirname "$0")/.."

filter="${1:-}"
log=$(mktemp)
trap 'rm -f "$log"' EXIT

dotnet build src/Weft.slnx -v q -nologo -clp:NoSummary >"$log" 2>&1
status=$?
problems=$(grep -E ': (warning|error) ' "$log" | sed -E 's|^'"$PWD"'/||; s/ \[[^]]*\.csproj\]$//' | sort -u)
if [[ $status -ne 0 || -n "$problems" ]]; then
  echo "BUILD $([[ $status -ne 0 ]] && echo FAILED || echo 'has warnings') ($(grep -c . <<<"$problems") lines):"
  if [[ -n "$problems" ]]; then head -60 <<<"$problems"; else tail -40 "$log"; fi
  exit 1
fi
[[ "$filter" == "--build" ]] && { echo "build ok, 0 warnings"; exit 0; }

args=(--no-build --no-ansi --progress off)
if [[ -d "src/Weft.Core.Tests/$filter" && -n "$filter" ]]; then
  args+=(--treenode-filter "/*/Weft.Core.Tests.$filter/*/*")
elif [[ -n "$filter" ]]; then
  args+=(--treenode-filter "/*/*/$filter/*")
fi
dotnet run --project src/Weft.Core.Tests "${args[@]}" >"$log" 2>&1
status=$?
total=$(grep -oP '^\s+total: \K\d+' "$log" | tail -1)
failed=$(grep -oP '^\s+failed: \K\d+' "$log" | tail -1)
if [[ $status -eq 0 && "${failed:-0}" == 0 && -n "$total" ]]; then
  echo "build ok, 0 warnings, ${total} tests passed${filter:+ (filter: $filter)}"
  exit 0
fi
echo "TESTS FAILED (${failed:-?} of ${total:-?}):"
grep -vE 'TestResults/|In process file artifacts|^\s*$' "$log" | sed -E 's|'"$PWD"'/||g' | head -150
exit 1
