#!/usr/bin/env sh

set -eu

if [ -n "${BASH_SOURCE+x}" ]; then
    # shellcheck disable=SC3054
    SCRIPT_PATH="${BASH_SOURCE[0]}"
else
    SCRIPT_PATH="$0"
fi
SCRIPT_DIR=$(cd "$(dirname "$SCRIPT_PATH")" && pwd)
GITVERSION_FILE="$SCRIPT_DIR/build/obj/gitversion.json"

for arg in "$@"; do
    case "$arg" in
        --version)
            if [ -f "$GITVERSION_FILE" ]; then
                V=$(grep '"InformationalVersion":' "$GITVERSION_FILE" | cut -d '"' -f 4 | head -n 1)
                if [ -n "$V" ]; then
                    printf '%s\n' "$V"
                    exit 0
                fi
            fi
            ;;
    esac
done

{
    if [ -n "${BASH_VERSION:-}" ]; then
        # shellcheck disable=SC3028
        "${BASH:-bash}" --version 2>&1 | head -n1
    elif [ -n "${ZSH_VERSION:-}" ]; then
        zsh --version 2>&1 | head -n1
    else
        echo "shell: unknown (login shell is ${SHELL:-unknown})"
    fi
} >&2

os_kernel=$(uname -s 2>/dev/null || echo "unknown")

case "$os_kernel" in
    *MSYS* | *Cygwin* | *MINGW*)
        SCRIPT_DIR=$(cygpath "$SCRIPT_DIR")
        ;;
esac

###########################################################################
# CONFIGURATION
###########################################################################

BUILD_PROJECT_FILE="$SCRIPT_DIR/build/build.csproj"
TEMP_DIRECTORY="$SCRIPT_DIR/build/temp"
DOTNET_DIRECTORY="$TEMP_DIRECTORY/dotnet-sdk"
GLOBAL_JSON="$SCRIPT_DIR/global.json"

DOTNET_INSTALL_URL="https://dot.net/v1/dotnet-install.sh"
DOTNET_CHANNEL="STS"

export AVALONIA_TELEMETRY_OPTOUT=1
export DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DO_NOT_TRACK=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_NOLOGO=1

###########################################################################
# EXECUTION
###########################################################################

if [ "$os_kernel" = "Darwin" ] && [ "${SKIP_MACOS_VERSION_CHECK:-}" != "1" ]; then
    USER_MACOS_VERSION=$(sw_vers -productVersion)
    USER_MACOS_VERSION_INT=$(echo "$USER_MACOS_VERSION" | awk -F. '{ printf "%d%02d", $1, $2 }')
    REQUIRED_VERSION_INT=1203

    if [ "$USER_MACOS_VERSION_INT" -lt "$REQUIRED_VERSION_INT" ]; then
        echo "macOS version 12.3 or higher is required. Your version is too old and the build will likely fail. Continue anyway? (y/n)"
        read -r response
        case "$response" in
            [yY] | [yY][eE][sS]) ;;
            *)
                echo "Build aborted by user."
                exit 1
                ;;
        esac
    fi
fi

IS_CI="${CI:-}"
IS_COPR="${COPR_PROJECT:-}${COPR_USERNAME:-}${COPR_CHROOT:-}"

# The version checks run from SCRIPT_DIR so global.json is resolved from the
# repo, not from wherever the caller happened to invoke the script.
if command -v dotnet >/dev/null 2>&1 && (cd "$SCRIPT_DIR" && dotnet --version >/dev/null 2>&1); then
    DOTNET_EXE=$(command -v dotnet)
    export DOTNET_EXE
elif [ -x "$DOTNET_DIRECTORY/dotnet" ] && (cd "$SCRIPT_DIR" && "$DOTNET_DIRECTORY/dotnet" --version >/dev/null 2>&1); then
    export DOTNET_EXE="$DOTNET_DIRECTORY/dotnet"
    export PATH="$DOTNET_DIRECTORY:$PATH"
elif { [ "$IS_CI" = "true" ] || [ -n "$IS_COPR" ]; } && [ "${ALLOW_DOTNET_DOWNLOAD:-0}" != "1" ]; then
    echo "Error: Automatic download of .NET is not allowed in CI or COPR environments. Set ALLOW_DOTNET_DOWNLOAD=1 to allow downloading." >&2
    exit 1
else
    DOTNET_INSTALL_FILE="$TEMP_DIRECTORY/dotnet-install.sh"
    mkdir -p "$TEMP_DIRECTORY"

    if command -v curl >/dev/null 2>&1; then
        curl -Lsfo "$DOTNET_INSTALL_FILE" "$DOTNET_INSTALL_URL"
    elif command -v wget >/dev/null 2>&1; then
        wget -qO "$DOTNET_INSTALL_FILE" "$DOTNET_INSTALL_URL"
    else
        echo "Error: Neither curl nor wget is available. Please install curl or wget to download the .NET SDK." >&2
        exit 1
    fi
    chmod +x "$DOTNET_INSTALL_FILE"

    if [ -f "$GLOBAL_JSON" ] && grep -q '"version"' "$GLOBAL_JSON"; then
        "$DOTNET_INSTALL_FILE" --install-dir "$DOTNET_DIRECTORY" --jsonfile "$GLOBAL_JSON" --no-path
    else
        "$DOTNET_INSTALL_FILE" --install-dir "$DOTNET_DIRECTORY" --channel "$DOTNET_CHANNEL" --no-path
    fi
    export DOTNET_EXE="$DOTNET_DIRECTORY/dotnet"
    export PATH="$DOTNET_DIRECTORY:$PATH"
fi

echo "Microsoft (R) .NET SDK version $(cd "$SCRIPT_DIR" && "$DOTNET_EXE" --version)" >&2

env "$DOTNET_EXE" build "$BUILD_PROJECT_FILE" -nodeReuse:false -p:UseSharedCompilation=false -p:NoWarn=true -nologo -clp:NoSummary --verbosity quiet
exec env "$DOTNET_EXE" run --project "$BUILD_PROJECT_FILE" --no-build -- "$@"
