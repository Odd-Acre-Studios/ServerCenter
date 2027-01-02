#!/usr/bin/env bash
#
# Looks for secrets and personal details in every commit ever made. The rules are in .gitleaks.toml. CI runs it too. It only reads.
#
# Usage:    ./Scripts/check-repo.sh
#
# Needs what setup.sh gets.
#
set -euo pipefail

if [ $# -gt 0 ]; then echo "error: unknown option '$1'. Usage: $0" >&2; exit 1; fi
cd "$(dirname "${BASH_SOURCE[0]}")/.."
PATH="$PWD/.tools:$PATH"
command -v gitleaks >/dev/null 2>&1 || { echo "error: gitleaks was not found. Run ./Scripts/setup.sh first." >&2; exit 1; }
if [ "$(git rev-parse --is-shallow-repository)" = true ]; then echo "error: this clone has only part of the history, so older secrets would be missed" >&2; exit 1; fi

gitleaks git . --config .gitleaks.toml --redact --no-banner --verbose
