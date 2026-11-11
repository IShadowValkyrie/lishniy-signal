#!/usr/bin/env bash
set -eu
SIGNAL_PROJECT_DIR="$(cd -- "$(dirname -- "$0")/.." && pwd)"
SIGNAL_REPOSITORY_NAME="${1:-lishniy-signal}"
cd "$SIGNAL_PROJECT_DIR"
if git remote get-url origin >/dev/null 2>&1; then
  echo "В репозитории уже есть origin. Повторный репозиторий создавать не нужно."
  exit 1
fi
if ! gh auth status >/dev/null 2>&1; then
  echo "Сначала выполните gh auth login и войдите в аккаунт владельца."
  exit 1
fi
exec gh repo create "$SIGNAL_REPOSITORY_NAME" --private --source "$SIGNAL_PROJECT_DIR" --remote origin --push
