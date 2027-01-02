#!/usr/bin/env bash
#
# Says whether a release exists on GitHub: SKIP=true if it does, SKIP=false if GitHub says it doesn't. In CI that goes to the next steps too.
# When GitHub gives no clear answer it stops with an error, so a release is never built by mistake. It only reads.
#
# Usage:    ./Scripts/release-check.sh <tag>
# Example:  ./Scripts/release-check.sh agent-v0.1.25
#
# Needs the .NET 10 SDK and gh, logged in (in CI: GH_TOKEN).
#
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
command -v dotnet >/dev/null 2>&1 || { echo "error: dotnet was not found. Install the .NET 10 SDK." >&2; exit 1; }
dotnet run --project tools/RepoTools -- release-check "$@"
