#!/usr/bin/env sh

set -euo

APP_NAME="SnapX"
VERSION="1.0.0"
PAYLOAD_DIR="./tarball"

case "${1:-}" in
  -h|--help|-?)
    cat <<EOF
$APP_NAME Installer v$VERSION

Usage:
  $0 [options]

Options:
  /SILENT             Skip welcome and confirmation, show progress, auto-accept defaults
  /VERYSILENT         Like /SILENT but hides progress dialog as well
  /NORUN              Do not launch the app after installation

  install_scope=TYPE  Set install scope (User or System-Wide)
  telemetry=yes|no    Enable or disable telemetry
  launch_app=yes|no   Decide whether to launch SnapX after installation
  confirm=yes|no      Automatically confirm or deny installation
  show_welcome=no     Skip the welcome screen

Standard Help Flags:
  -h, --help, -?      Show this help message and exit

Notes:
  The /SILENT and /VERYSILENT options are convenience presets
  designed for compatibility with ShareX's installer.

  ⚠️ When using /SILENT or /VERYSILENT, other configuration options
     such as install_scope, telemetry, or confirm will be ignored

Examples:
  $0 /SILENT
  $0 install_scope=System-Wide confirm=yes

EOF
    exit 0
    ;;
esac

for arg in "$@"; do
  case "$arg" in
    *=*)
      key="${arg%%=*}"
      val="${arg#*=}"
      case "$key" in
        install_scope|telemetry|confirm|show_welcome|launch_app)
          export "$key=$val"
          ;;
        *)
          echo "Warning: Unknown argument '$key' will be ignored." >&2
          ;;
      esac
      ;;
  esac
done

if ! command -v zenity >/dev/null 2>&1; then
  cat >&2 <<EOF

zenity is not installed or not in PATH.

Please install zenity:
  Debian/Ubuntu: sudo apt install zenity
  Fedora: sudo dnf install zenity
  Arch Linux: sudo pacman -S zenity

After installation, please rerun this script.

EOF
  exit 1
fi

info() {
  title="$1"
  text="$2"
  zenity --info --title="$title" --width=400 --text="$text"
}

error() {
  title="$1"
  text="$2"
  zenity --error --title="$title" --text="$text"
}

question_yesno() {
  title="$1"
  text="$2"
  zenity --question --title="$title" --text="$text"
}

list_radiolist() {
  title="$1"
  text="$2"
  shift 2
  zenity --list --radiolist --title="$title" --text="$text" --column="Select" --column="Install Type" --column="Description" "$@" 2>/dev/null
}

list_checklist() {
  title="$1"
  text="$2"
  shift 2
  zenity --list --checklist --title="$title" --text="$text" --column="Enabled" --column="Feature" "$@" 2>/dev/null
}

progress_start() {
  title="$1"
  text="$2"
  (while true; do echo "10"; sleep 0.3; echo "50"; sleep 0.3; echo "100"; sleep 0.3; done) | zenity --progress --title="$title" --text="$text" --auto-close --width=400 &
  echo $!
}

progress_end() {
  pid="$1"
  kill "$pid" 2>/dev/null || true
  wait "$pid" 2>/dev/null || true
}

normalize_boolean() {
  case "${1:-}" in
    1 | y | yes | true | Y | YES | TRUE | Yes | True) echo "true" ;;
    0 | n | no | false | N | NO | FALSE | No | False) echo "false" ;;
    *) echo "" ;;
  esac
}

show_welcome="${show_welcome:-yes}"

for arg in "$@"; do
  case "$arg" in
    /SILENT)
      show_welcome="no"
      confirm="yes"
      show_progress="yes"
      ;;
    /VERYSILENT)
      show_welcome="no"
      confirm="yes"
      show_progress="no"
      ;;
    /NORUN)
      launch_app="no"
      ;;
  esac
done

normalized=$(normalize_boolean "$show_welcome")

case "$normalized" in
  true)
    info "$APP_NAME Installer" "Welcome to the $APP_NAME Installer\n\nVersion: $VERSION\n\nClick OK to continue."
    ;;
  false)
    ;;
  *)
    echo "Invalid value for show_welcome: '$show_welcome'" >&2
    info "$APP_NAME Installer" "Welcome to the $APP_NAME Installer\n\nVersion: $VERSION\n\nClick OK to continue."
    ;;
esac

if [ -n "${install_scope:-}" ]; then
  echo "Using installation scope from command line: $install_scope"
elif [ "${confirm:-}" = "yes" ]; then
  install_scope="User"
  echo "Auto-confirm enabled — defaulting install scope to: $install_scope"
else
  install_scope=$(list_radiolist \
    "Choose Installation Type" \
    "Where do you want to install $APP_NAME?" \
    TRUE "User" "Install to ~/.local/bin, ~/.local/lib, ~/.local/share" \
    FALSE "System-Wide" "Install to /opt/SnapX (requires sudo)")
fi

if [ -z "$install_scope" ]; then
  echo "No installation scope selected. Exiting."
  exit 1
fi

normalize_telemetry() {
  case "${1:-}" in
    1 | y | yes | YES | Yes | true | TRUE | True)
      echo "Enable Telemetry"
      ;;
    0 | n | no | NO | No | false | FALSE | False)
      echo ""
      ;;
    *)
      echo "$1"
      ;;
  esac
}

if [ -n "${telemetry:-}" ]; then
  telemetry=$(normalize_telemetry "$telemetry")
  echo "Using telemetry selection from command line: ${telemetry:-<none>}"
elif [ "${confirm:-}" = "yes" ]; then
  telemetry="Enable Telemetry"
  echo "Auto-confirm enabled — defaulting telemetry to: $telemetry"
else
  while true; do
    if ! telemetry=$(list_checklist \
      "Optional Features" \
      "Help us improve SnapX by enabling anonymous telemetry.\n\nNothing evil, I promise — just performance and error data to help improve the app.\n\nYou can view the privacy policy below before consenting." \
      TRUE "Enable Telemetry" \
      FALSE "View Privacy Policy"); then
      telemetry=""
      break
    fi

    if echo "$telemetry" | grep -q "View Privacy Policy"; then
      telemetry=$(echo "$telemetry" | grep -v "View Privacy Policy" || true)

      if command -v xdg-open >/dev/null; then
        xdg-open "$PAYLOAD_DIR/PRIVACY.md" &
      elif command -v gnome-open >/dev/null; then
        gnome-open "$PAYLOAD_DIR/PRIVACY.md" &
      elif command -v open >/dev/null; then
        open "$PAYLOAD_DIR/PRIVACY.md" &
      else
        info "Privacy Policy" "Can't find a way to open the privacy policy file. Please open $PAYLOAD_DIR/PRIVACY.md manually."
      fi
      continue
    fi
    break
  done
fi

summary_text="You chose:\n\nInstall Type: $install_scope\nTelemetry: "
if echo "$telemetry" | grep -q "Enable Telemetry"; then
  summary_text="$summary_text Enabled"
else
  summary_text="$summary_text Disabled"
fi

REQUIRED_BYTES=$(du -sb "$PAYLOAD_DIR" | awk '{print $1}')
REQUIRED_MB=$(( (REQUIRED_BYTES + 1024*1024 - 1) / (1024*1024) ))

TARGET_DIR="$([ "$install_scope" = "System-Wide" ] && echo "/opt/SnapX" || echo "${XDG_LOCAL_BASE:-$HOME/.local}")"

find_existing_parent_dir() {
  dir="$1"
  while [ ! -d "$dir" ]; do
    parent=$(dirname "$dir")
    [ "$dir" = "$parent" ] && break
    dir="$parent"
  done
  echo "$dir"
}

check_disk_space() {
  existing_parent=$(find_existing_parent_dir "$TARGET_DIR")
  AVAILABLE_MB=$(df -Pm "$existing_parent" | awk 'NR==2 {print $4}')
}

while true; do
  check_disk_space
  if [ "$AVAILABLE_MB" -lt "$REQUIRED_MB" ]; then
    USER_CHOICE=$(list_radiolist \
      "Low Disk Space" \
      "Not enough disk space at:\n$existing_parent\n\nRequired: ${REQUIRED_MB}MB\nAvailable: ${AVAILABLE_MB}MB\n\nWhat would you like to do?" \
      TRUE "Retry disk space check" "Check again" \
      FALSE "Bypass and continue anyway (not recommended)" "Continue despite low space" \
      FALSE "Cancel installation" "Exit installer")

    case "$USER_CHOICE" in
      "Retry disk space check") continue ;;
      "Bypass and continue anyway (not recommended)") break ;;
      "Cancel installation"|"") exit 1 ;;
    esac
  else
    break
  fi
done

normalize_confirm() {
  case "${1:-}" in
    1 | y | yes | YES | Yes | true | TRUE | True)
      return 0
      ;;
    0 | n | no | NO | No | false | FALSE | False)
      return 1
      ;;
    *)
      return 2
      ;;
  esac
}

if [ -n "${confirm:-}" ]; then
  normalize_confirm "$confirm"
  case $? in
    0) echo "Confirmation received from command line: yes" ;;
    1)
      info "Installation Cancelled" "No changes were made."
      exit 0
      ;;
    2)
      echo "Invalid value for confirm: '$confirm'" >&2
      echo "Expected: yes/no, 1/0, true/false" >&2
      exit 1
      ;;
  esac
else
  if ! question_yesno "Confirm Installation" "$summary_text\n\nProceed with installation?"; then
    info "Installation Cancelled" "No changes were made."
    exit 0
  fi
fi

if [ -z "${show_progress:-}" ]; then
  show_progress="yes"
fi

show_progress_norm=$(normalize_boolean "$show_progress")

if [ "$show_progress_norm" = "true" ]; then
  PROG_PID=$(progress_start "$APP_NAME Installer" "Installing $APP_NAME...")
  sleep 3
  progress_end "$PROG_PID"
fi

if [ -n "${launch_app:-}" ]; then
  echo "Using launch_app value from command line: $launch_app"
elif [ "${confirm:-}" = "yes" ]; then
  launch_app="yes"
else
  launch_app=$(list_radiolist \
    "$APP_NAME Installation Complete" \
    "$APP_NAME was successfully installed.\n\nWould you like to launch it now?" \
    TRUE "Yes, launch $APP_NAME" "" \
    FALSE "No, just close the installer" "")
fi

launch_normalized=$(normalize_boolean "$launch_app")

if [ "$launch_normalized" = "true" ]; then
  echo "Imagine $APP_NAME launching..."
fi

exit 0
