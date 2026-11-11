#!/usr/bin/env bash
set -euo pipefail
export UNITY_NON_INTERACTIVE=1
export UNITY_NO_BANNER=1
export UNITY_NO_PAGER=1
# Soft GL via the Cloud Agent virtual display (llvmpipe). Required for Game View capture
# when an agent later opens the Editor without -nographics.
export DISPLAY="${DISPLAY:-:1}"
ulimit -n 4096 || true

# start races desktop-init; wait for the VNC X server, then settle.
display_num="${DISPLAY#:}"
for _ in $(seq 1 90); do
  if [[ -S "/tmp/.X11-unix/X${display_num}" ]] && xdpyinfo -display "$DISPLAY" >/dev/null 2>&1; then
    break
  fi
  sleep 1
done
if ! xdpyinfo -display "$DISPLAY" >/dev/null 2>&1; then
  echo "Display $DISPLAY is not ready; Unity Game View capture needs the VNC X server." >&2
  exit 1
fi
# xdpyinfo can succeed a moment before GTK/Unity can open the display.
sleep 5

if ! unity license status --format json >/dev/null 2>&1; then
  licensing_client="${HOME}/.config/unityhub/external-modules/licensingClient/Unity.Licensing.Client"
  if [[ -z "${UNITY_EMAIL:-}" || -z "${UNITY_PASSWORD:-}" || ! -x "$licensing_client" ]]; then
    echo "Unity license is inactive. UNITY_EMAIL and UNITY_PASSWORD are required to activate Unity Personal on this machine." >&2
    exit 1
  fi
  "$licensing_client" --activate-all --include-personal \
    --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/unity-license-activate.log
fi

if [[ ! -f ProjectSettings/ProjectVersion.txt ]]; then
  echo "No Unity project in $PWD" >&2
  exit 1
fi

version="$(awk -F': ' '/^m_EditorVersion: / { print $2; exit }' ProjectSettings/ProjectVersion.txt)"
if [[ -n "$version" ]]; then
  unity terms accept "$version" --yes >/tmp/unity-terms-accept.log || true
fi

# Do not open the Editor here. Install already warms Library and closes it.
# Leaving a --batchmode Editor from start holds the project lock, so agents that
# need to upgrade or reopen with a different Editor must kill that process first.
if unity status --project-path "$PWD" --format json >/dev/null 2>&1; then
  echo "Unity Editor is already running for $PWD; leaving it alone."
  exit 0
fi

echo "Unity display, license, and software terms ready for $PWD (Editor left closed; open or upgrade freely)."
