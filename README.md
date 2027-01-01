<p align="center">
  <a href="https://github.com/SnapXL/SnapX">
    <img src="./.github/Linux.png" alt="SnapX Banner" />
  </a>
</p>
<h1 align="center">SnapX</h1>
<h3 align="center">Screenshot it, record it, find it again, share it.</h3>
<h3 align="center">Built on the foundations of <a href="https://getsharex.com">ShareX</a>. </h3>

<p align="center"><a href="https://github.com/SnapXL/SnapX"><img src="./.github/Screenshot.webp" alt="SnapX Interface" /></a></p>

<br>
<div align="center">
  <a href="https://github.com/SnapXL/SnapX/actions/workflows/build.yml"><img src="https://badgen.net/github/checks/SnapXL/SnapX/develop?label=Build" alt="GitHub Workflow Status" /></a>
  <a href="./LICENSE.md"><img src="https://badgen.net/github/license/SnapXL/SnapX?color=green" alt="License" /></a>
  <a href="https://github.com/SnapXL/SnapX/releases/latest"><img src="https://badgen.net/github/release/SnapXL/SnapX?label=Release&color=green" alt="Release" /></a>
  <a href="https://github.com/SnapXL/SnapX/releases/latest"><img src="https://img.shields.io/github/downloads/SnapXL/SnapX/total?label=Downloads" alt="Downloads" /></a>
  <br>
  <br>
  <a href="https://aur.archlinux.org/pkgbase/snapx"><img src="https://raw.githubusercontent.com/ok-coder1/devins-badges-contrib/refs/heads/v3/assets/compact/available/aur_vector.svg" height="40" alt="AUR Package Base" /></a>
  <a href="https://github.com/BrycensRanch/homebrew-repo"><img src="https://raw.githubusercontent.com/ok-coder1/devins-badges-contrib/refs/heads/v3/assets/compact/available/homebrew_vector.svg" height="40" alt="Homebrew Tap" /></a>
  <a href="https://snapcraft.io/ui-snapx"><img src="https://raw.githubusercontent.com/ok-coder1/devins-badges-contrib/refs/heads/v3/assets/compact/available/snapcraft_vector.svg" height="40" alt="Get it from the Snap Store" /></a>
  <br>
  <a href="https://github.com/SnapXL/SnapX/wiki/Adding-DEB-RPM-repository"><img src="https://img.shields.io/badge/RPMs%2FDEBs_repository-51A2DA?style=flat&logo=linux&logoColor=white&labelColor=294172" height="40" width="244" alt="Get it from our repository" /></a>
  <a href="https://nightly.link/SnapXL/SnapX/workflows/build/develop?preview"><img src="https://img.shields.io/badge/Flatpak_available-51A2DA?style=flat&logo=flatpak&logoColor=white&labelColor=294172" height="40" width="244" alt="Get it from our repository" /></a>
  <br>
  <a href="https://discord.gg/ys3ZCzttVQ"><img src="https://cdn.jsdelivr.net/npm/@intergrav/devins-badges@3/assets/compact/social/discord-singular_vector.svg" height="40" alt="Discord" /></a>
  <a href="https://ko-fi.com/BrycensRanch"><img src="https://cdn.jsdelivr.net/npm/@intergrav/devins-badges@3/assets/compact/donate/kofi-singular_vector.svg" height="40" alt="Support me on Ko-fi" /></a>
  <a href="https://paypal.me/BrycensRanch"><img src="https://cdn.jsdelivr.net/npm/@intergrav/devins-badges@3/assets/compact/donate/paypal-singular_vector.svg" height="40" alt="Support me on PayPal" /></a>
</div>
<br>

> [!CAUTION]
> SnapX is in **Early Access**. Expect rough edges, and please tell us when you hit one.

# What you get

- **Find any screenshot again.** SnapX reads the text in your images and describes what's in them, so you can just search.
- **Copy from preview,** Want to copy a piece of text from your screenshot? Just select it and copy. No need to rerun OCR.
- **No pile of duplicates.** Identical images are detected for you.
- **Automatically organized.** Screenshots are organized by their content and context, without requiring manual sorting.
- **Your history is the app.** The main window is one endlessly scrolling view of everything you've captured.
- **HDR that looks right.** Save true HDR screenshots as JPEG XL, EXR or PNG, or convert to SDR with GPU-accelerated tone mapping. We also support HDR recording.
- **Screen recording built in.** Our own native pipeline. FFmpeg is optional and not bundled.
- **Instant Replay mode.** Want to save the last 30 seconds of what you were doing? Got you.
- **Scrolling screenshots.** Just like the way they used to work in old ShareX versions.
- **Advanced GIF creation, editing, and optimization.** Takes all features from dedicated GIF programs. REMOVEME.
- **Fewer settings.** We set sensible defaults and removed the knobs you shouldn't need. The ones you care about are still there.
- **Links that work.** Images and videos upload to [img.fish](https://img.fish/) by default, because we no longer want to depend on Imgur.
- **Easy move from ShareX.** SnapX detects your ShareX install and asks if you want to import it.
- **Your uploaders come along.** `.sxcu` custom uploaders work, as do about 95% of ShareX’s destinations.
- **Resumable uploads.** Uploads survive crashes and connection drops, so your files don't disappear into the ether.
- **Private by default.** OCR and image description run on your computer, no one else's.

## Supported Desktop Environments

It is actively tested on:

- **KDE Plasma** <img src="https://kde.org/images/plasma.svg" alt="KDE Plasma Logo" height="25" width="25"/>
- **GNOME** <img src="https://github.com/user-attachments/assets/97fe5498-ea11-42af-ab09-f4c5f46ef4b0" alt="GNOME Logo" height="25" width="25"/>
- **Hyprland**

We also use direct X11 screenshot capture on X based environments.

> [!TIP]
> Other desktop environments or Wayland compositors, like Budgie, Cinnamon, MATE, and any others that have the right screenshot portal, should work, but they haven't been officially tested.

## Packaging

**Quick Install**:

Our quick install script uses standard packaging tools and system package managers. No custom package format or proprietary installer.

```sh
curl https://snapx.sh | sh
```

SnapX is packaged on:

- **[Flathub](https://flathub.org/en/apps/sh.snapx.SnapX)** <img src="https://external-content.duckduckgo.com/iu/?u=https%3A%2F%2Fexplore-feed.github.com%2Ftopics%2Fflathub%2Fflathub.png&f=1&nofb=1&ipt=cb6313cb5d5c5cd5287f6fa628b8583c53fd57ed1d8262cf6cbba2b549916bd1&ipo=images" alt="Flathub Logo" height="25" width="25" />
- **Snapcraft:** [`ui-snapx`](https://snapcraft.io/ui-snapx) <img src="https://upload.wikimedia.org/wikipedia/en/a/ae/Snapcraft-logo-bird.svg" alt="Snapcraft Logo" height="25" width="25"/>
- **Homebrew:**  [BrycensRanch/homebrew-repo](https://github.com/BrycensRanch/homebrew-repo) <img src="https://raw.githubusercontent.com/Homebrew/brew.sh/main/assets/img/homebrew.svg" alt="Homebrew Logo" height="25" width="25" />
- **DEB/RPM Repo:** [Setup Instructions](https://github.com/SnapXL/SnapX/wiki/Adding-DEB-RPM-repository)
- **AUR:** [`snapx-ui`](https://aur.archlinux.org/packages/snapx-ui) <img src="https://github.com/user-attachments/assets/e9e43ff4-118a-4db1-8f71-9489adafcbf9" alt="Arch Linux Logo" height="30" width="30" />

Additionally, you can download nightly builds from [here](https://nightly.link/SnapXL/SnapX/workflows/build/develop?preview).


## Small by design

**SnapX ships as a single ~40 MiB executable. ShareX GPUI 0.6.0, by comparison, unpacks to ~397 MiB — nearly 10× larger.**

To be fair, ShareX GPUI bundles substantial third-party dependencies, including FFmpeg and ONNX Runtime, which serve legitimate functionality. However, its main application executable alone accounts for approximately **146 MiB**.

SnapX takes a different approach: OCR models are downloaded on first use, keeping the initial distribution lean. An internet connection is required for that initial download, and packagers can distribute the models separately.

See exactly what's included in our [SBOM](link).

<sub>Comparison of Linux x64 distributions. ShareX GPUI 0.6.0 extracted size includes bundled dependencies and OCR models; executable size measured separately. SnapX figure represents its executable.</sub>

## At home on your system

| Platform | How SnapX captures |
| --- | --- |
| Windows | Direct3D11 and Windows.Graphics.Capture |
| macOS | ScreenCaptureKit |
| Linux (Wayland) | Your compositor's own protocols first, then XDG portals, then X11 |
| Linux (X11) | Direct X11 capture |

**Hotkeys on Wayland** follow the same idea: your compositor's hotkey protocol if it has one, then the hotkey portal, then X11. If your compositor does it well, you get that experience.

**Actively tested on** KDE Plasma, GNOME and Hyprland.

**Text recognition** is powered by [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) and runs on your GPU on every platform, through Vulkan or Metal.

## Tested before it reaches you

Extensive automated testing has caught hundreds of bugs before they could reach you. We also have a 2 week release train that way beta testers catch bugs before they end up in your screenshots.

## How we use AI

Not to pile on features. We use it to spend our time on what you actually ask for. So ask: [open an issue](https://github.com/SnapXL/SnapX/issues).

## Who's behind it

SnapX comes from a long-time ShareX user and ShareX community moderator in Florida who is extremely passionate about software. I know what people love about ShareX, and I want you to have it wherever you work.

SnapX is an independent project. It's development started in 2024. The ShareX project doesn't support it, so please report SnapX bugs here.

## Under the hood

- Uses [.NET 11 with NativeAOT](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/overview) and [SkiaSharp](https://dotnet.github.io/SkiaSharp) (cross-platform image processing).
- Uses [Avalonia UI](https://avaloniaui.net/) for its cross-platform interface. Avalonia has been actively developed since 2013, with an established ecosystem, mature rendering infrastructure, extensive documentation, and years of production use. We prefer proven technology over constantly chasing new frameworks.
- Respects [XDG directory specification](https://specifications.freedesktop.org/basedir-spec/latest/), Symlinks ~/Documents/SnapX to respective config/data directory.
- Supports PNG (including animated variant), WEBP (including animated variant), AVIF, JPEG, JPEG XL, OpenEXR, GIFs, TIFF, and BMP image formats.
- You can pipe files into SnapX via the CLI.
- Allows you to fully configure SnapX via the Command Line via command flags & environment variables. Additionally, you can configure SnapX using the Windows Registry.
- Uses [OpenTelemetry](https://opentelemetry.io/) for built-in telemetry and automatic error reporting. Issues can be diagnosed without requiring users to manually submit bug reports or attach log files.
- Automated testing to catches regressions and maintains stability.
- As a user, you do **NOT** need to have .NET installed. Whether you're on Linux, Windows, macOS, or FreeBSD.


SnapX brings the familiar ShareX experience to more platforms, with a modern interface, searchable screenshot history, built-in recording, and a focus on keeping things fast and lightweight.

You will *not* receive any support from the ShareX project for this software. \
If you have any issues with this project or would like us to add any new feature, please **open an issue** in this repository or use the [`#development`](https://discord.com/channels/1267996919922430063/1404876855861051562) channel in our [Discord](https://discord.gg/ys3ZCzttVQ).

## Building & Contributing

Contributions are welcome.
See [`BUILDING.md`](./.github/BUILDING.md) for build instructions.

The documentation for contributing can be found at [`CONTRIBUTING.md`](./.github/CONTRIBUTING.md).

## 🤝 Our Soul 💖

<div align="center">
  <h3>👨‍💻 Espresso Consortium</h3>
    <p><em>Turning caffeine into code, and bugs into features.</em></p>
    <p>The architects, packagers, documentation writers, debuggers, and morning birds currently building SnapX.</p>
  <table border="0">
    <tr>
      <td align="center" width="150">
        <a href="https://github.com/BrycensRanch">
          <b>BrycensRanch (Lead)</b>
          <br>
          <img src="https://github.com/BrycensRanch.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
      <td align="center" width="150">
        <a href="https://github.com/ok-coder1">
          <b>ok-coder1 (Team)</b>
          <br>
          <img src="https://github.com/ok-coder1.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
      <td align="center" width="150">
        <a href="https://github.com/Rune580">
          <b>Rune580</b>
          <br>
          <img src="https://github.com/Rune580.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
      <td align="center" width="150">
        <a href="https://github.com/norz3n">
          <b>norz3n</b>
          <br>
          <img src="https://github.com/norz3n.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
    </tr>
  </table>
</div>

<div align="center">
  <h3>💸 The Caffeine & Infrastructure Cartel</h3>
  <p>These charitable people support our early morning server maintenance and coding sessions. Their donations literally keeps the lights on and the compilers warm.</p>

  <table border="0">
    <tr>
      <td align="center" width="150">
        <a href="https://github.com/Rsslone">
          <b>Rsslone (Tommy)</b>
          <br>
          <img src="https://github.com/Rsslone.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
      <td align="center" width="150">
        <a href="https://github.com/Skorlok">
          <b>Skorlok</b>
          <br>
          <img src="https://github.com/Skorlok.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
      <td align="center" width="150">
        <a href="https://github.com/Abdullah16M">
          <b>Abdullah16M</b>
          <br>
          <img src="https://github.com/Abdullah16M.png?size=100" width="85" style="border-radius:50%">
        </a>
      </td>
    <td align="center" width="150">
      <b>Anonymous Backer</b>
      <br>
      <img src="https://t3.ftcdn.net/jpg/06/97/24/84/360_F_697248427_3i5BB12ezUHJ1LUj3EbroqkwpSkpBh9J.jpg" width="85" style="border-radius:50%">
      <br>
      <small>Ledger ID: 511687...</small>
    </td>
    </tr>
  </table>
<a href="https://github.com/sponsors/BrycensRanch"><img src="https://img.shields.io/github/sponsors/BrycensRanch?logo=github&logoColor=pink&label=GitHub%20Sponsors" alt="GitHub Sponsors"></a>
<a href="https://liberapay.com/BrycensRanch"><img src="https://img.shields.io/liberapay/receives/BrycensRanch?logo=liberapay&label=Liberapay" alt="Liberapay Receive Badge" /></a>
<a href="https://ko-fi.com/BrycensRanch"><img src="https://badgen.net/badge/KoFi/Buy%20me%20a%20coffee/ff5f5f?icon=kofi" alt="Ko-fi" /></a>

<p>
  <i>Your support translates directly into development time:</i>
</p>
<a href="https://wakatime.com/badge/user/98380b95-655e-40aa-bd54-064929ac4eb0/project/47ad010c-c5a6-4a79-af64-277af9ae982f">
  <img src="https://wakatime.com/badge/user/98380b95-655e-40aa-bd54-064929ac4eb0/project/47ad010c-c5a6-4a79-af64-277af9ae982f.svg" alt="wakatime">
</a>
<img alt="GitHub commit activity by BrycensRanch" src="https://img.shields.io/github/commit-activity/m/SnapXL/SnapX?authorFilter=BrycensRanch&logo=github">
</div>

<br>

<div align="center">
  <h3>🔬 Battle-tested by a select few</h3>
<table border="0">
  <tr>
    <td align="center" width="120">
      <a href="https://discord.com/users/164445443680370688">
        <b>Horo</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/164445443680370688/c3903fec7b8194538f361f07f8158dc3.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/182579271095681024">
        <b>Freako95</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/182579271095681024/6d06b134101abdee90f324ce9bd5728a.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/182674215424622592">
        <b>トミー (tommy.sama)</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/182674215424622592/702f394eb560bfb04fa64aaf371720cd.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/224868029610197002">
        <b>Tobi</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/224868029610197002/b25365f9df561c83ea39c948f561ffd4.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/277518977033437185">
        <b>Skorlok</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/277518977033437185/967acee9feb87a326dc8a98e32514912.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
  </tr>
  <tr>
    <td align="center" width="120">
      <a href="https://discord.com/users/354370875878801419">
        <b>Tape1</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/354370875878801419/6b2cdd67625303b8991b08e2ef76d906.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/362670720972619777">
        <b>Ione 15</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/362670720972619777/9f722e792194a1728d356c7af79de67c.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/474221560031608833">
        <b>Lee</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/474221560031608833/8e447f29d00eb191cb0421fe4e91273e.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/615785223296253953">
        <b>Tari</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/615785223296253953/44ac4c5c337af5cc827ae6e9ca091ea6.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
    <td align="center" width="120">
      <a href="https://discord.com/users/677619920657317936">
        <b>revolume</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/677619920657317936/bbd30a5d9c1876c53f391fdd7a4d138a.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
  </tr>
  <tr>
    <td align="center" width="120">
      <a href="https://discord.com/users/821472922140803112">
        <b>Luna</b>
        <br>
        <img src="https://cdn.discordapp.com/avatars/821472922140803112/09023e78e4afe943e440806188f77539.webp?size=80" width="70" style="border-radius:50%">
      </a>
    </td>
  </tr>
</table>
</div>


## Roadmap

See [`Progress.md`](./.github/Progress.md).
