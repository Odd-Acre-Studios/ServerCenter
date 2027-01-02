#!/usr/bin/env bash
#
# Makes a fresh clone ready: gets gitleaks, which looks for secrets, into .tools/, which git ignores, and turns on the hook that runs it
# before each commit. Its addresses and checksums are in tools/tools.json.
#
# Usage:    ./Scripts/setup.sh [--check]
# Example:  ./Scripts/setup.sh
#
#   --check   only say what is missing; change nothing. Ends with an error if something is.
#
# Needs the .NET 10 SDK. Running it again is safe. To undo it: delete .tools/ and run  git config --unset core.hooksPath
#
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
command -v dotnet >/dev/null 2>&1 || { echo "error: dotnet was not found. Install the .NET 10 SDK." >&2; exit 1; }
dotnet run --project tools/RepoTools -- setup "$@"
