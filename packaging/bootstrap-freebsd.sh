#!/usr/bin/env sh

set -eu

if [ "$(uname -s)" != "FreeBSD" ]; then
    echo "Error: This script only supports FreeBSD." >&2
    exit 1
fi

DOTNET_VERSION="11.0.101-freebsd"
DOTNET_BASE_URL="https://github.com/Thefrank/dotnet-freebsd-cross-sb-gha/releases/download/$DOTNET_VERSION"

case "$(uname -m)" in
    amd64|x86_64)
        ARCH="x64"
        ;;
    arm64|aarch64)
        ARCH="arm64"
        ;;
    *)
        echo "Unsupported architecture: $(uname -m)" >&2
        exit 1
        ;;
esac

sudo pkg install -y \
    curl icu terminfo-db libunwind libinotify \
    brotli openssl lttng-ust krb5 llvm ffmpeg sqlite3 \
    sudo patchelf git flock xorg xorg-vfbserver \
    dbus glx-utils pciutils dmidecode cmake gawk

TMP_DIR=$(mktemp -d)
trap 'rm -rf "$TMP_DIR"' EXIT HUP INT TERM

SDK_ARCHIVE="dotnet-sdk-$DOTNET_VERSION-$ARCH.tar.gz"

curl -fL "$DOTNET_BASE_URL/$SDK_ARCHIVE" \
    -o "$TMP_DIR/dotnet.tar.gz"

# Install SDK
sudo mkdir -p /usr/lib/dotnet
sudo tar -xzf "$TMP_DIR/dotnet.tar.gz" -C /usr/lib/dotnet
sudo ln -sf /usr/lib/dotnet/dotnet /usr/local/bin/dotnet

# Verify installation
dotnet --info
