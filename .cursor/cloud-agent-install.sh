#!/usr/bin/env bash
set -euo pipefail
export UNITY_NON_INTERACTIVE=1
export UNITY_NO_BANNER=1
export UNITY_NO_PAGER=1
export DEBIAN_FRONTEND=noninteractive

if ! command -v unity >/dev/null 2>&1; then
  curl -fsSL https://unity.com/install.sh | bash
fi
if [[ ! -e /usr/local/bin/unity ]]; then
  sudo ln -sfn "${HOME}/.local/bin/unity" /usr/local/bin/unity
fi

sudo apt-get update -qq
sudo apt-get install -y --no-install-recommends \
  git-lfs \
  libgtk-3-0t64 \
  libnss3 \
  libasound2t64 \
  libxss1 \
  libglu1-mesa \
  libxtst6 \
  libnotify4 \
  libcap2 \
  xvfb \
  libgbm1 \
  libxcursor1 \
  libxrandr2 \
  libxi6 \
  libvulkan1 \
  mesa-vulkan-drivers \
  ca-certificates \
  cpio

git lfs install --skip-repo
git lfs pull

# Exit 4 means the licensing client is installed and no license is active yet.
if ! unity license status --format json >/dev/null 2>&1; then
  license_status=$?
  if [[ "$license_status" -ne 4 ]]; then
    exit "$license_status"
  fi
fi

if ! unity license status --format json >/dev/null 2>&1; then
  licensing_client="${HOME}/.config/unityhub/external-modules/licensingClient/Unity.Licensing.Client"
  if [[ -n "${UNITY_EMAIL:-}" && -n "${UNITY_PASSWORD:-}" && -x "$licensing_client" ]]; then
    "$licensing_client" --activate-all --include-personal \
      --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/unity-license-activate.log
  fi
fi

version="$(awk -F': ' '/^m_EditorVersion: / { print $2; exit }' ProjectSettings/ProjectVersion.txt)"
changeset="$(sed -n 's/^m_EditorVersionWithRevision: .*(\([0-9a-fA-F][0-9a-fA-F]*\)).*/\1/p' ProjectSettings/ProjectVersion.txt | head -1)"
if [[ -z "$version" || -z "$changeset" ]]; then
  echo "Could not read the Unity editor version from ProjectSettings/ProjectVersion.txt" >&2
  exit 1
fi

if ! unity editors --installed --format json | grep -q "\"version\": \"${version}\""; then
  unity install "$version" -c "$changeset" --accept-eula --yes --set-default
fi

# Persist Software Terms so non-batchmode opens (and Hub-launched upgrades) are not blocked.
unity terms accept "$version" --yes >/tmp/unity-terms-accept.log

# Import once so later agents boot with a warm Library, then close so the snapshot
# does not leave an Editor holding the project lock.
if [[ ! -d Library/ScriptAssemblies ]]; then
  ulimit -n 4096 || true
  unity open "$PWD" --batchmode --until-ready --timeout 1800 --args "-nographics -logFile /tmp/unity-editor-import.log"
  unity close "$PWD" --timeout 120
fi
