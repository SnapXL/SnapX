#!/usr/bin/env sh
set -eu

APP_NAME="SnapX"
APP_NAME_LOWER=$(echo "$APP_NAME" | tr '[:upper:]' '[:lower:]')
APP_GITHUB_REPO="SnapXL/SnapX"
PACKAGE_REPO_URL="https://pkg.snapx.sh"
CHANNELS="stable nightly rc beta alpha next"
DEFAULT_CHANNEL="nightly"

PKG_LINUX_NATIVE="snapx-ui"
PKG_SNAP="ui-snapx"
PKG_FLATPAK="sh.snapx.SnapX"
PKG_WINGET="SnapXL.SnapX"
PKG_CHOCO="snapx"
PKG_SCOOP="snapx"
PKG_HOMEBREW_TAP="BrycensRanch/repo"
PKG_HOMEBREW="snapx"
PKG_OPENSUSE_USER="BrycensRanch"

APPIMAGE_DIR="${HOME}/Applications"
APPIMAGE_PATH="${APPIMAGE_DIR}/${APP_NAME}.AppImage"

APTABASE_KEY="A-US-4105716286"
APTABASE_URL="https://us.aptabase.com/api/v0/events"

DRY_RUN=${DRY_RUN:-0}

ACTION=""
CHANNEL=""
OS_TYPE=""
DISTRO_IDS=""
DISTRO_FAMILY="unknown" # deb | rpm | zypper | aur | apk | nix | unknown
INSTALL_METHOD="unknown"
INSTALL_LOCATION=""
ERROR_REPORTED=0

if [ -t 1 ] && [ "${TERM:-}" != "dumb" ] && [ -z "${NO_COLOR:-}" ]; then
    BOLD=$(printf '\033[1m')
    DIM=$(printf '\033[2m')
    RED=$(printf '\033[0;31m')
    GREEN=$(printf '\033[0;32m')
    YELLOW=$(printf '\033[1;33m')
    BLUE=$(printf '\033[0;34m')
    CYAN=$(printf '\033[0;36m')
    NC=$(printf '\033[0m')
else
    BOLD='' DIM='' RED='' GREEN='' YELLOW='' BLUE='' CYAN='' NC=''
fi

case "${LC_ALL:-${LC_CTYPE:-${LANG:-}}}" in
    *[Uu][Tt][Ff]-8*|*[Uu][Tt][Ff]8*)
        SYM_OK="✔" SYM_ERR="✖" SYM_WARN="▲" SYM_INFO="•" SYM_STEP="➜" SYM_PROMPT="❯" SYM_RULE="─"
        ;;
    *)
        SYM_OK="+" SYM_ERR="x" SYM_WARN="!" SYM_INFO="-" SYM_STEP=">" SYM_PROMPT=">" SYM_RULE="-"
        ;;
esac

if [ -t 2 ]; then
    CURL_PROGRESS="--progress-bar"
else
    CURL_PROGRESS="-sS"
fi

log_step()    { printf '\n%s%s %s%s\n' "$BOLD$CYAN" "$SYM_STEP" "$*" "$NC"; }
log_info()    { printf '  %s%s%s %s\n' "$BLUE" "$SYM_INFO" "$NC" "$*"; }
log_success() { printf '  %s%s%s %s\n' "$GREEN" "$SYM_OK" "$NC" "$*"; }
log_warn()    { printf '  %s%s%s %s\n' "$YELLOW" "$SYM_WARN" "$NC" "$*" >&2; }
log_dry()     { printf '  %s[dry run] %s%s\n' "$DIM" "$*" "$NC"; }
log_error() {
    ERROR_REPORTED=1
    printf '  %s%s%s %s\n' "$RED" "$SYM_ERR" "$NC" "$*" >&2
}

on_exit() {
    status=$?
    if [ "$status" -eq 130 ]; then
        printf '\n' >&2
        log_warn "Cancelled."
    elif [ "$status" -ne 0 ] && [ "$ERROR_REPORTED" != "1" ]; then
        log_error "Unexpected error (exit code ${status})."
    fi
    exit "$status"
}

trap on_exit EXIT
trap 'exit 130' INT

# Exit without the generic error message (the cause was already logged).
abort() {
    ERROR_REPORTED=1
    exit 1
}

print_rule() {
    i=0
    while [ "$i" -lt "$1" ]; do
        printf '%s' "$SYM_RULE"
        i=$((i + 1))
    done
    printf '\n'
}

print_header() {
    title="${APP_NAME} quick installer"
    printf '\n%s%s%s\n%s' "$BOLD" "$title" "$NC" "$DIM"
    print_rule "${#title}"
    printf '%s' "$NC"
}

print_detail() {
    printf '  %s%-9s%s %s\n' "$DIM" "$1" "$NC" "$2"
}

print_done() {
    if [ "$DRY_RUN" = "1" ]; then
        message="Dry run complete, nothing was changed"
    else
        message="$1"
    fi
    printf '\n%s%s %s%s\n' "$BOLD$GREEN" "$SYM_OK" "$message" "$NC"
}

has() { command -v "$1" >/dev/null 2>&1; }

is_ubuntu() {
    case "$DISTRO_IDS" in
        *ubuntu*) return 0 ;;
        *)        return 1 ;;
    esac
}

# Read from the terminal even when the script itself is piped in.
read_answer() {
    if [ -t 0 ]; then
        read -r answer
    else
        { read -r answer < /dev/tty; } 2>/dev/null
    fi
}

# Usage: choose TITLE DEFAULT_VALUE "value|Label"...
# Menu goes to stderr; prints the chosen value. Accepts a number or a value.
choose() {
    title="$1"
    default_value="$2"
    shift 2

    default_index=1
    index=1
    for item in "$@"; do
        if [ "${item%%|*}" = "$default_value" ]; then
            default_index=$index
        fi
        index=$((index + 1))
    done
    count=$((index - 1))

    {
        printf '\n%s%s%s\n' "$BOLD" "$title" "$NC"
        index=1
        for item in "$@"; do
            suffix=""
            if [ "$index" = "$default_index" ]; then
                suffix=" ${DIM}(default)${NC}"
            fi
            printf '  %s%d)%s %s%s\n' "$CYAN" "$index" "$NC" "${item#*|}" "$suffix"
            index=$((index + 1))
        done
    } >&2

    while true; do
        printf '\n%s%s%s Select [1-%d, default %d]: ' "$CYAN" "$SYM_PROMPT" "$NC" "$count" "$default_index" >&2
        answer=""
        if ! read_answer; then
            printf '\n' >&2
        fi
        answer=$(printf '%s' "${answer:-$default_index}" | tr '[:upper:]' '[:lower:]')

        index=1
        for item in "$@"; do
            value="${item%%|*}"
            if [ "$answer" = "$index" ] || [ "$answer" = "$value" ]; then
                printf '%s\n' "$value"
                return 0
            fi
            index=$((index + 1))
        done
        log_warn "Please enter a number from 1 to ${count}."
    done
}

confirm() {
    printf '\n%s%s%s %s [y/N] ' "$CYAN" "$SYM_PROMPT" "$NC" "$1" >&2
    answer=""
    if ! read_answer; then
        printf '\n' >&2
    fi
    case "$answer" in
        y|Y|yes|Yes|YES) return 0 ;;
        *)               return 1 ;;
    esac
}

announce() {
    if [ "$DRY_RUN" = "1" ]; then
        log_dry "$*"
    else
        printf '  %s$ %s%s\n' "$DIM" "$*" "$NC"
    fi
}

run_cmd() {
    announce "$*"
    if [ "$DRY_RUN" != "1" ]; then
        "$@"
    fi
}

root_prefix() {
    if [ "$(id -u)" = "0" ]; then
        return 0
    fi
    if has sudo; then
        echo "sudo"
    elif has doas; then
        echo "doas"
    fi
}

as_root() {
    prefix=$(root_prefix)
    if [ "$(id -u)" != "0" ] && [ -z "$prefix" ]; then
        log_error "Root privileges required. Install sudo or doas, or run as root."
        abort
    fi
    $prefix "$@"
}

run_as_root() {
    prefix=$(root_prefix)
    announce "${prefix:+$prefix }$*"
    if [ "$DRY_RUN" != "1" ]; then
        as_root "$@"
    fi
}

# Reads the file content from stdin.
write_file_as_root() {
    if [ "$DRY_RUN" = "1" ]; then
        log_dry "write $1"
        cat > /dev/null
    else
        log_info "Writing $1"
        as_root tee "$1" > /dev/null
    fi
}

download_file() {
    run_cmd curl -fL $CURL_PROGRESS -o "$1" "$2"
}

channel_suffix() {
    if [ "$CHANNEL" = "stable" ]; then
        echo ""
    else
        echo "-${CHANNEL}"
    fi
}

detect_os_type() {
    case "$(uname -s)" in
        Darwin)               echo "macos" ;;
        FreeBSD)              echo "freebsd" ;;
        MINGW*|CYGWIN*|MSYS*) echo "windows" ;;
        *)                    echo "linux" ;;
    esac
}

detect_distro_ids() {
    if [ -f /etc/os-release ]; then
        ( . /etc/os-release; echo "${ID:-unknown} ${ID_LIKE:-}" ) | tr '[:upper:]' '[:lower:]'
    else
        echo "unknown"
    fi
}

detect_distro_family() {
    case "$DISTRO_IDS" in
        *debian*|*ubuntu*|*mint*|*pop*|*zorin*|*elementary*|*kali*|*devuan*|*deepin*|*raspbian*) echo "deb" ;;
        *fedora*|*rhel*|*centos*|*rocky*|*alma*|*nobara*|*amzn*|*ol*|*mageia*|*openmandriva*|*epel*) echo "rpm" ;;
        *opensuse*)                                            echo "zypper" ;;
        *arch*|*manjaro*|*endeavouros*|*garuda*|*artix*)       echo "aur" ;;
        *alpine*)                                              echo "apk" ;;
        *nixos*)                                               echo "nix" ;;
        *)                                                     echo "unknown" ;;
    esac
}

detect_windows_installer() {
    if has winget || has winget.exe; then
        echo "winget"
    elif has choco || has choco.exe; then
        echo "chocolatey"
    elif has scoop; then
        echo "scoop"
    else
        echo "msi"
    fi
}

detect_windows_arch() {
    machine=$(uname -m 2>/dev/null || true)
    case "$machine" in
        x86_64|amd64)  echo "X64" ;;
        aarch64|arm64) echo "Arm64" ;;
        i[3-6]86)      echo "X86" ;;
        *)
            case "${PROCESSOR_ARCHITECTURE:-}" in
                AMD64) echo "X64" ;;
                ARM64) echo "Arm64" ;;
                x86)   echo "X86" ;;
                *)     echo "${machine:-X64}" ;;
            esac
            ;;
    esac
}

os_display_name() {
    case "$OS_TYPE" in
        macos)   echo "macOS $(sw_vers -productVersion 2>/dev/null || true)" ;;
        freebsd) echo "FreeBSD $(uname -r | cut -d'-' -f1)" ;;
        windows)
            windows_version=$(powershell.exe -NoProfile -Command "(Get-CimInstance Win32_OperatingSystem).Version" 2>/dev/null | tr -d '\r' || true)
            echo "Windows ${windows_version:-$(uname -r)}"
            ;;
        *)
            if [ -f /etc/os-release ]; then
                ( . /etc/os-release; echo "${NAME:-Linux}${VERSION_ID:+ $VERSION_ID}" )
            elif [ -f /etc/lsb-release ]; then
                ( . /etc/lsb-release; echo "${DISTRIB_ID:-Linux} ${DISTRIB_RELEASE:-}" )
            else
                echo "Linux $(uname -r)"
            fi
            ;;
    esac
}

# Reads the releases JSON on stdin and prints the asset URL of the highest
# version matching $CHANNEL. Args: extension, architecture, required, forbidden.
select_asset_by_semver() {
    tr '\n' ' ' | LC_ALL=C awk \
        -v channel="$CHANNEL" -v ext="$1" -v arch="$2" -v required="$3" -v forbidden="$4" '

        function semver_key(tag, github_prerelease,    core, prerelease, parts, count, i, key) {
            sub(/^[vV]/, "", tag)
            sub(/\+.*/, "", tag)

            core = tag
            prerelease = ""
            if (index(tag, "-") > 0) {
                core = substr(tag, 1, index(tag, "-") - 1)
                prerelease = substr(tag, index(tag, "-") + 1)
            }

            split(core, parts, ".")
            key = sprintf("%09d.%09d.%09d", parts[1] + 0, parts[2] + 0, parts[3] + 0)

            if (prerelease == "" && github_prerelease != "true") return key "_1_"
            if (prerelease == "") prerelease = "prerelease"

            key = key "_0_"
            count = split(prerelease, parts, ".")
            for (i = 1; i <= count; i++) {
                if (i > 1) key = key "."
                if (parts[i] ~ /^[0-9]+$/) key = key sprintf("0_%09d", parts[i] + 0)
                else                       key = key "1_" parts[i]
            }
            return key
        }

        BEGIN { channel = tolower(channel) }

        {
            release_count = split($0, releases, "\"tag_name\":")
            for (r = 2; r <= release_count; r++) {
                release = releases[r]

                if (!match(release, /^ *"[^"]*"/)) continue
                tag = substr(release, RSTART, RLENGTH)
                gsub(/[ "]/, "", tag)
                if (tag == "") continue

                github_prerelease = (release ~ /"prerelease": *true/) ? "true" : "false"
                is_prerelease = (index(tag, "-") > 0 || github_prerelease == "true")

                if (channel == "stable") matches_channel = !is_prerelease
                else                     matches_channel = is_prerelease || index(tolower(tag), channel) > 0
                if (!matches_channel) continue

                key = semver_key(tag, github_prerelease)
                remaining = release
                while (match(remaining, /"browser_download_url": *"[^"]*"/)) {
                    url = substr(remaining, RSTART, RLENGTH)
                    remaining = substr(remaining, RSTART + RLENGTH)
                    sub(/^"browser_download_url": *"/, "", url)
                    sub(/"$/, "", url)

                    if (ext != "" && substr(url, length(url) - length(ext) + 1) != ext) continue
                    if (arch != "" && index(url, arch) == 0) continue
                    if (required != "" && index(url, required) == 0) continue
                    if (forbidden != "" && index(url, forbidden) > 0) continue

                    print key " " url
                }
            }
        }' \
        | LC_ALL=C sort -k1,1 \
        | tail -n 1 \
        | cut -d' ' -f2
}

# Args: extension, architecture, required substring, forbidden substring.
latest_asset_url() {
    if [ "$DRY_RUN" = "1" ]; then
        echo "https://github.com/${APP_GITHUB_REPO}/releases/download/v0.4.0-${CHANNEL}/${APP_NAME}${3:+-$3}-0.4.0-${2}${1}"
        return 0
    fi

    releases=$(curl -fsSL "https://api.github.com/repos/${APP_GITHUB_REPO}/releases?per_page=100" 2>/dev/null) || {
        log_error "Could not fetch release information from GitHub (${APP_GITHUB_REPO})."
        return 1
    }

    url=$(printf '%s\n' "$releases" | select_asset_by_semver "$1" "$2" "$3" "$4")
    if [ -z "$url" ]; then
        log_error "No ${1} download found for ${2} on the '${CHANNEL}' channel."
        return 1
    fi
    echo "$url"
}

send_install_telemetry() {
    if [ "${DISABLE_TELEMETRY:-0}" = "1" ] || [ "${DO_NOT_TRACK:-0}" = "1" ] || \
       [ "${SNAPX_DISABLETELEMETRY:-0}" = "1" ] || [ "${CI:-false}" = "true" ]; then
        return 0
    fi

    if [ "$DRY_RUN" = "1" ]; then
        log_dry "send anonymous install metric"
        return 0
    fi

    log_info "Sending an anonymous install metric (set DO_NOT_TRACK=1 to opt out)"

    timestamp=$(date -u +"%Y-%m-%dT%H:%M:%S.000Z")
    random_part=$(awk 'BEGIN { srand(); print int(rand() * 89999999 + 10000000) }')
    session_id="$(date +%s)${random_part}"

    payload=$(printf '[{"timestamp":"%s","sessionId":"%s","eventName":"install_completed","systemProps":{"osName":"%s","locale":"en-US","sdkVersion":"posix-script@1.0.0"},"props":{"installer":"quick_install.sh","channel":"%s","install_type":"%s","action":"%s"}}]' \
        "$timestamp" "$session_id" "$(os_display_name)" "$CHANNEL" "$INSTALL_METHOD" "$ACTION")

    curl -s -X POST "$APTABASE_URL" \
        -H "Content-Type: application/json" \
        -H "App-Key: $APTABASE_KEY" \
        -d "$payload" \
        --max-time 2 > /dev/null 2>&1 || true
}

uninstall_app() {
    log_step "Uninstalling $APP_NAME"

    case "$OS_TYPE" in
        macos)   uninstall_homebrew ;;
        windows) uninstall_windows ;;
        freebsd) remove_appimage ;;
        linux)
            uninstall_homebrew
            uninstall_snap
            uninstall_flatpak
            uninstall_native_package
            remove_appimage
            ;;
    esac
}

uninstall_homebrew() {
    if has brew; then
        run_cmd brew uninstall "$PKG_HOMEBREW" || true
        run_cmd brew untap "$PKG_HOMEBREW_TAP" || true
    fi
}

uninstall_windows() {
    case "$(detect_windows_installer)" in
        winget)     run_cmd winget uninstall "$PKG_WINGET" || true ;;
        chocolatey) run_cmd choco uninstall "$PKG_CHOCO" -y || true ;;
        scoop)      run_cmd scoop uninstall "$PKG_SCOOP" || true ;;
    esac
}

uninstall_snap() {
    if has snap && snap list "$PKG_SNAP" >/dev/null 2>&1; then
        run_as_root snap remove "$PKG_SNAP" || true
    fi
}

is_flatpak_installed() {
    has flatpak && flatpak list "--$1" 2>/dev/null | grep -q "$PKG_FLATPAK"
}

uninstall_flatpak() {
    if is_flatpak_installed system; then
        run_as_root flatpak uninstall -y --system "$PKG_FLATPAK" || true
    fi
    if is_flatpak_installed user; then
        run_cmd flatpak uninstall -y --user "$PKG_FLATPAK" || true
    fi
}

remove_appimage() {
    run_cmd rm -f "$APPIMAGE_PATH" "./${APP_NAME}.AppImage"
}

uninstall_native_package() {
    case "$DISTRO_FAMILY" in
        deb)
            if dpkg -l "$PKG_LINUX_NATIVE" >/dev/null 2>&1; then
                run_as_root apt-get purge -y "$PKG_LINUX_NATIVE" || true
            fi
            run_as_root rm -f /etc/apt/sources.list.d/openrepo-"${APP_NAME_LOWER}"-deb*.list \
                              /usr/share/keyrings/openrepo-"${APP_NAME_LOWER}"-deb*.gpg
            run_as_root apt-get update >/dev/null 2>&1 || true
            ;;
        rpm)
            run_as_root "$(rpm_package_manager)" remove -y "$PKG_LINUX_NATIVE" || true
            run_as_root rm -f /etc/yum.repos.d/"${APP_NAME_LOWER}"-rpm*.repo
            ;;
        zypper)
            run_as_root zypper --non-interactive remove "$PKG_LINUX_NATIVE" || true
            run_as_root rm -f /etc/zypp/repos.d/home_"${PKG_OPENSUSE_USER}"_"${APP_NAME_LOWER}"_*.repo
            ;;
        aur)
            if pacman -Qs "$PKG_LINUX_NATIVE" >/dev/null 2>&1; then
                run_as_root pacman -R --noconfirm "$PKG_LINUX_NATIVE" || true
            fi
            ;;
        apk) run_as_root apk del "$PKG_LINUX_NATIVE" || true ;;
        nix) run_cmd nix-env -e "$PKG_LINUX_NATIVE" || true ;;
    esac
}

rpm_package_manager() {
    if has dnf; then
        echo "dnf"
    else
        echo "yum"
    fi
}

install_app() {
    log_step "Installing $APP_NAME"

    case "$OS_TYPE" in
        macos)   install_macos ;;
        windows) install_windows ;;
        freebsd) install_freebsd ;;
        linux)   install_linux ;;
    esac

    send_install_telemetry
    print_install_summary
    prompt_run_app
}

print_install_summary() {
    print_done "$APP_NAME installed"
    printf '\n'
    print_detail "Channel" "$CHANNEL"
    print_detail "Method" "$INSTALL_METHOD"
    if [ -n "$INSTALL_LOCATION" ]; then
        print_detail "Location" "$INSTALL_LOCATION"
    fi
}

install_homebrew() {
    run_cmd brew tap "$PKG_HOMEBREW_TAP"
    if [ "$OS_TYPE" = "linux" ]; then
        run_cmd brew trust "$PKG_HOMEBREW_TAP"
    fi
    run_cmd brew install -y "$PKG_HOMEBREW"
}

install_macos() {
    if ! has brew; then
        log_error "Homebrew is not installed. Get it from https://brew.sh and run this script again."
        abort
    fi
    INSTALL_METHOD="homebrew"
    install_homebrew
}

install_windows() {
    INSTALL_METHOD=$(detect_windows_installer)

    case "$INSTALL_METHOD" in
        winget)     run_cmd winget install "$PKG_WINGET" --accept-package-agreements --accept-source-agreements ;;
        chocolatey) run_cmd choco install "$PKG_CHOCO" -y ;;
        scoop)      run_cmd scoop install "$PKG_SCOOP" ;;
        msi)        install_msi ;;
    esac
}

install_msi() {
    log_info "No package manager found, using the MSI installer"
    msi_url=$(latest_asset_url ".msi" "$(detect_windows_arch)" "" "") || abort

    download_file "${APP_NAME}.msi" "$msi_url"
    run_cmd msiexec.exe /i "${APP_NAME}.msi" /qn
}

install_freebsd() {
    INSTALL_METHOD="appimage"
    install_appimage
}

install_appimage() {
    # FreeBSD builds are identified by name.
    if [ "$OS_TYPE" = "freebsd" ]; then
        required="FreeBSD"
        forbidden=""
    else
        required=""
        forbidden="FreeBSD"
    fi

    log_info "Looking up the latest '${CHANNEL}' AppImage"
    appimage_url=$(latest_asset_url ".AppImage" "$(uname -m)" "$required" "$forbidden") || abort

    run_cmd mkdir -p "$APPIMAGE_DIR"
    download_file "$APPIMAGE_PATH" "$appimage_url"
    run_cmd chmod +x "$APPIMAGE_PATH"
    INSTALL_LOCATION="$APPIMAGE_PATH"
}

method_available() {
    case "$1" in
        snap)       has snap ;;
        flatpak_*)  has flatpak ;;
        homebrew)   has brew ;;
    esac
}

linux_methods() {
    if is_ubuntu; then
        candidates="snap flatpak_system flatpak_user homebrew"
    else
        candidates="flatpak_system flatpak_user snap homebrew"
    fi

    echo "native"
    for candidate in $candidates; do
        if method_available "$candidate"; then
            echo "$candidate"
        fi
    done
    echo "appimage"
}

method_label() {
    case "$1" in
        native)         echo "System package (deb/rpm/aur/nix/apk/zypper)" ;;
        snap)           echo "Snap" ;;
        flatpak_system) echo "Flatpak (system-wide)" ;;
        flatpak_user)   echo "Flatpak (current user)" ;;
        homebrew)       echo "Homebrew" ;;
        appimage)       echo "AppImage (~/Applications)" ;;
    esac
}

select_linux_method() {
    if [ "$DRY_RUN" = "1" ]; then
        method=${TEST_METHOD:-native}
        if ! linux_methods | grep -qx "$method"; then
            log_error "Unavailable method '${method}'."
            abort
        fi
        echo "$method"
        return 0
    fi

    default_method="native"
    if is_ubuntu && has snap; then
        default_method="snap"
    fi

    set --
    for method in $(linux_methods); do
        set -- "$@" "${method}|$(method_label "$method")"
    done
    choose "How would you like to install ${APP_NAME}?" "$default_method" "$@"
}

install_linux() {
    method=$(select_linux_method)
    install_with_method "$method"
}

snap_channel_flag() {
    case "$CHANNEL" in
        nightly|next|alpha) echo "--edge" ;;
        beta|rc)            echo "--beta" ;;
    esac
}

install_with_method() {
    case "$1" in
        native)
            INSTALL_METHOD="$DISTRO_FAMILY"
            install_native
            ;;
        snap)
            INSTALL_METHOD="snap"
            run_as_root snap install "$PKG_SNAP" "$(snap_channel_flag)"
            ;;
        flatpak_system)
            INSTALL_METHOD="flatpak_system"
            run_as_root flatpak install --system -y flathub "$PKG_FLATPAK"
            ;;
        flatpak_user)
            INSTALL_METHOD="flatpak_user"
            run_cmd flatpak install --user -y flathub "$PKG_FLATPAK"
            ;;
        homebrew)
            INSTALL_METHOD="homebrew_linux"
            install_homebrew
            ;;
        appimage)
            INSTALL_METHOD="appimage"
            install_appimage
            ;;
    esac
}

install_native() {
    case "$DISTRO_FAMILY" in
        deb)    install_deb ;;
        rpm)    install_rpm ;;
        zypper) install_suse ;;
        aur)    install_aur ;;
        apk)    run_as_root apk add "$PKG_LINUX_NATIVE" ;;
        nix)    run_cmd nix-env -iA nixos."$PKG_LINUX_NATIVE" ;;
        *)
            log_warn "Unrecognized distribution, falling back to AppImage"
            INSTALL_METHOD="appimage"
            install_appimage
            ;;
    esac
}

install_deb() {
    run_as_root apt-get update
    run_as_root apt-get install -y curl gnupg

    repo_name="${APP_NAME_LOWER}-deb$(channel_suffix)"
    repo_url="${PACKAGE_REPO_URL}/${repo_name}"
    gpg_key="/usr/share/keyrings/openrepo-${repo_name}.gpg"

    announce "curl -fsSL ${repo_url}/public.gpg | gpg --dearmor -o ${gpg_key}"
    if [ "$DRY_RUN" != "1" ]; then
        curl -fsSL "${repo_url}/public.gpg" | as_root gpg --yes --dearmor -o "$gpg_key"
    fi
    echo "deb [arch=any signed-by=${gpg_key}] ${repo_url}/ stable main" \
        | write_file_as_root "/etc/apt/sources.list.d/openrepo-${repo_name}.list"

    run_as_root apt-get update
    run_as_root apt-get install -y "$PKG_LINUX_NATIVE"
}

install_rpm() {
    repo_name="${APP_NAME_LOWER}-rpm$(channel_suffix)"

    write_file_as_root "/etc/yum.repos.d/${repo_name}.repo" <<EOF
[${repo_name}]
name=${repo_name}
baseurl=${PACKAGE_REPO_URL}/${repo_name}
enabled=1
repo_gpgcheck=0
gpgcheck=0
gpgkey=${PACKAGE_REPO_URL}/${repo_name}/public.gpg
EOF

    run_as_root "$(rpm_package_manager)" install -y "$PKG_LINUX_NATIVE"
}

suse_target() {
    ( . /etc/os-release
      case "${ID:-}|${VERSION_ID:-}" in
          *slowroll*) echo "openSUSE_Slowroll" ;;
          *\|15.*)    echo "openSUSE_Leap_${VERSION_ID}" ;;
          *)          echo "openSUSE_Tumbleweed" ;;
      esac )
}

install_suse() {
    target=$(suse_target)
    repo_id="home_${PKG_OPENSUSE_USER}_${APP_NAME_LOWER}_${CHANNEL}"
    repo_url="https://download.opensuse.org/repositories/home:/${PKG_OPENSUSE_USER}/${target}"

    write_file_as_root "/etc/zypp/repos.d/${repo_id}.repo" <<EOF
[${repo_id}]
name=${PKG_OPENSUSE_USER} OBS Repo - ${APP_NAME} (${target} - ${CHANNEL})
type=rpm-md
baseurl=${repo_url}/
gpgcheck=1
gpgkey=${repo_url}/repodata/repomd.xml.key
enabled=1
EOF

    run_as_root zypper --non-interactive refresh
    run_as_root zypper --non-interactive install "$PKG_LINUX_NATIVE"
}

install_aur() {
    aur_helper=""
    for candidate in yay paru; do
        if has "$candidate"; then
            aur_helper="$candidate"
            break
        fi
    done

    if [ -z "$aur_helper" ]; then
        log_error "No AUR helper found (yay or paru). Install ${PKG_LINUX_NATIVE} from the AUR manually."
        abort
    fi
    run_cmd "$aur_helper" -S --noconfirm "$PKG_LINUX_NATIVE"
}

prompt_run_app() {
    if [ "$DRY_RUN" = "1" ]; then
        return 0
    fi
    if confirm "Launch ${APP_NAME} now?"; then
        launch_app
    fi
}

launch_app() {
    case "$OS_TYPE" in
        macos)
            open -a "$APP_NAME" 2>/dev/null || open -a "$PKG_HOMEBREW" 2>/dev/null || true
            ;;
        windows)
            powershell.exe -NoProfile -Command "Start-Process '$APP_NAME'" 2>/dev/null || true
            ;;
        *)
            launch_unix_app
            ;;
    esac
}

launch_detached() {
    "$@" >/dev/null 2>&1 &
}

find_installed_appimage() {
    found=""
    for file in "${APPIMAGE_DIR}/${APP_NAME}"*.AppImage; do
        if [ -x "$file" ]; then
            found="$file"
        fi
    done
    echo "$found"
}

launch_unix_app() {
    for candidate in "$(find_installed_appimage)" "$APP_NAME_LOWER" "${APP_NAME_LOWER}-ui"; do
        if [ -n "$candidate" ] && has "$candidate"; then
            launch_detached "$candidate"
            return 0
        fi
    done

    if has snap && snap list "$PKG_SNAP" >/dev/null 2>&1; then
        launch_detached snap run "$PKG_SNAP"
    elif is_flatpak_installed system || is_flatpak_installed user; then
        launch_detached flatpak run "$PKG_FLATPAK"
    else
        log_warn "Could not find $APP_NAME to launch. Open it from your application menu."
    fi
}

usage() {
    cat <<EOF
Usage: quick_install.sh [ACTION] [OPTIONS]

Actions:
  install        Install ${APP_NAME}
  reinstall      Remove and install again (alias: repair)
  uninstall      Remove ${APP_NAME}

Options:
  -c, --channel NAME   Release channel: ${CHANNELS}
  -h, --help           Show this help

Environment:
  DRY_RUN=1            Print commands instead of running them
  DO_NOT_TRACK=1       Do not send the anonymous install metric
  NO_COLOR=1           Disable colored output
EOF
}

parse_args() {
    while [ $# -gt 0 ]; do
        case "$1" in
            --install|-i|install)                     ACTION="install" ;;
            --reinstall|--repair|-r|reinstall|repair) ACTION="reinstall" ;;
            --uninstall|-u|uninstall)                 ACTION="uninstall" ;;
            --channel=*)                              CHANNEL=${1#--channel=} ;;
            -c|--channel)
                if [ $# -lt 2 ]; then
                    log_error "Missing value for $1"
                    abort
                fi
                CHANNEL=$2
                shift
                ;;
            -h|--help)
                usage
                exit 0
                ;;
            *)
                log_error "Unknown option: $1 (see --help)"
                abort
                ;;
        esac
        shift
    done

    if [ -n "$CHANNEL" ]; then
        CHANNEL=$(printf '%s' "$CHANNEL" | tr '[:upper:]' '[:lower:]')
        if ! echo " $CHANNELS " | grep -q " $CHANNEL "; then
            log_error "Unknown channel '${CHANNEL}'. Choose one of: ${CHANNELS}"
            abort
        fi
    fi
}

select_action() {
    if [ -n "$ACTION" ]; then
        return 0
    fi
    if [ "$DRY_RUN" = "1" ]; then
        ACTION="install"
        return 0
    fi
    ACTION=$(choose "What would you like to do?" "install" \
        "install|Install" \
        "reinstall|Reinstall / repair" \
        "uninstall|Uninstall")
}

select_channel() {
    if [ -z "$CHANNEL" ] && [ "$DRY_RUN" = "1" ]; then
        CHANNEL=${TEST_CHANNEL:-$DEFAULT_CHANNEL}
    fi
    if [ -z "$CHANNEL" ]; then
        CHANNEL=$(choose "Which release channel?" "$DEFAULT_CHANNEL" \
            "stable|Stable" \
            "nightly|Nightly" \
            "rc|Release candidate" \
            "beta|Beta" \
            "alpha|Alpha" \
            "next|Next")
    fi
    log_info "Channel: ${BOLD}${CHANNEL}${NC}"
}

main() {
    parse_args "$@"

    OS_TYPE=$(detect_os_type)
    if [ "$OS_TYPE" = "linux" ]; then
        DISTRO_IDS=$(detect_distro_ids)
        DISTRO_FAMILY=$(detect_distro_family)
    fi

    print_header
    log_info "Detected $(os_display_name) ($(uname -m))"
    if [ "$DRY_RUN" = "1" ]; then
        log_warn "Dry run: commands are printed, not executed"
    fi

    select_action

    case "$ACTION" in
        uninstall)
            uninstall_app
            print_done "$APP_NAME uninstalled"
            ;;
        reinstall)
            uninstall_app
            select_channel
            install_app
            ;;
        *)
            select_channel
            install_app
            ;;
    esac
}

main "$@"
