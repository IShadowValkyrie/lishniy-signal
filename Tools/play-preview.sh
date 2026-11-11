#!/usr/bin/env bash
set -eu
SIGNAL_PROJECT_DIR="$(cd -- "$(dirname -- "$0")/.." && pwd)"
SIGNAL_PLAYER="$SIGNAL_PROJECT_DIR/Builds/Preview/Linux/LishniySignal.x86_64"
if [ ! -x "$SIGNAL_PLAYER" ]; then
  echo "Сначала соберите чистые версии через меню «Лишний сигнал» в Unity."
  exit 1
fi
exec "$SIGNAL_PLAYER" "$@"
