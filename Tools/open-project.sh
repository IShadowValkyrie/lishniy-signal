#!/usr/bin/env bash
set -eu
SIGNAL_PROJECT_DIR="$(cd -- "$(dirname -- "$0")/.." && pwd)"
SIGNAL_EDITOR="${SIGNAL_UNITY_EDITOR:-$HOME/.local/opt/unity/6000.6.8f1/Editor/Unity}"
if [ ! -x "$SIGNAL_EDITOR" ]; then
  echo "Укажите путь к Unity через SIGNAL_UNITY_EDITOR или добавьте проект в Unity Hub."
  exit 1
fi
exec "$SIGNAL_EDITOR" -projectPath "$SIGNAL_PROJECT_DIR" "$@"
