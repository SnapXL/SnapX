# Building SnapX

## Development Dependencies

- `git`
- `.NET 11 SDK` with Native AOT support
- `clang`
- `lld`
- `ffmpeg` (Linux/FreeBSD only, 8+)
- `fontconfig` development libraries

### Recommended IDE

[![Passenger IDE Banner](https://external-preview.redd.it/passenger-ide-v0-EE8oiGz8K8PwbIuCZCGvhMVxBheo1FFT3YHvgW27kMI.png?width=1080&crop=smart&auto=webp&s=f34c3905888c7db3b07d42ce57891c33ecc16165 "OSS IDE for C# and .NET")](https://passenger-ide.net/)

[Passenger](https://passenger-ide.net/) is the recommended IDE for SnapX development. It provides cross-platform C# and .NET development support. It is also using Avalonia and [open source](https://github.com/Zaneris/passenger).

## <img src="https://upload.wikimedia.org/wikipedia/commons/4/41/Fedora_icon_%282021%29.svg" alt="Fedora Logo" height="25" width="25"/> Fedora Linux 44+

```bash
sudo dnf install -y \
    git dotnet-sdk-aot-11.0 \
    clang llvm lld \
    fontconfig-devel \
    ffmpeg
```

## <img src="https://upload.wikimedia.org/wikipedia/commons/9/94/Ubuntu_logoib.svg" alt="Ubuntu Logo" height="25" width="25"/> Ubuntu 24.04+

```bash
sudo apt update && sudo apt install -y software-properties-common
sudo add-apt-repository ppa:dotnet/backports -y # Ubuntu 24.04 doesn't have .NET 10 packaged. Do not add this PPA on Ubuntu 24.10+
sudo add-apt-repository ppa:ubuntuhandbook1/ffmpeg9 -y # Ubuntu 24.04 doesn't have FFMPEG 9 packaged.
sudo apt install -y git dotnet-sdk-aot-11.0 ffmpeg clang lld libfontconfig-dev libsm6
```


## <img src="https://upload.wikimedia.org/wikipedia/commons/5/5f/Windows_logo_-_2012.svg" alt="Windows Logo" height="22" width="22"/> Windows 10 22H2+

End of life Windows versions are not supported. For example, Windows **Windows 11 22H2** is at its EOL and, thus, unsupported.

Windows Native AOT compilation requires Visual Studio's C++ toolchain (2026/2022).

```powershell
winget install --id Microsoft.VisualStudio.2026.Community --override "--quiet --add Microsoft.VisualStudio.Workload.NativeDesktop --includeRecommended"

winget install -e --id Git.Git
```

Visual Studio provides the native compiler and linker. Passenger can be used for everyday development.

## <img src="https://upload.wikimedia.org/wikipedia/commons/1/1b/Apple_logo_grey.svg" alt="Apple Logo" height="25" width="20"/> macOS 26 Tahoe+

Install Apple's command-line developer tools:

```zsh
xcode-select --install
```

```zsh
brew install dotnet clang lld
```

For MacPorts users:

```zsh
sudo port selfupdate
sudo port install dotnet-sdk-11 llvm
```

### <img src="https://github.com/user-attachments/assets/3909625f-91be-4abc-bde6-e222921119ad" alt="FreeBSD Logo" height="25" width="25"/> FreeBSD 14+

```bash
# You MUST clone the repo first.
packaging/bootstrap-freebsd.sh
```

## Building from Source

### System Requirements

- **Memory:** At least 8 GiB of available RAM; 16 GiB recommended.
- **Storage:** At least 15 GiB of free disk space.
- **Storage type:** An SSD is recommended.

### Clone the Repository

```bash
git clone https://github.com/SnapXL/SnapX.git
cd SnapX
```

### Build

Linux/macOS/FreeBSD/Windows using Git Bash:

```bash
./build.sh
```
Alternatively, use the .NET CLI:

```bash
dotnet publish -c Release
```

For additional information, see Microsoft's [Native AOT documentation](https://learn.microsoft.com/dotnet/core/deploying/native-aot).
