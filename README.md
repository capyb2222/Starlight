# Starlight

Fork of [Starlight](https://github.com/kitkat-multiverse/Starlight). Currently supports OSREL7.3.0.

<p align="center">
  <img src="Assets/banner.png" width="100%">
</p>

## Note from the maintainer

This is early and unstable. A LOT of features is not implemented at all (shop, quests, widgets, map, co-op, etc), so try it yourself and see what works.

If you need help, open an issue and I will try my best.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Game client OSREL7.3.0
- [Starlight-Resources](https://github.com/capyb2222/Starlight-Resources).
- [Starlight-Patch](https://github.com/capyb2222/Starlight-Patch).

## Setup

1. Clone (make sure to add --recurse-submodules):

   ```
   git clone --recurse-submodules https://github.com/capyb2222/Starlight.git
   ```

   If you forgot the flag, run `git submodule update --init`.

2. Make a new folder called `Resources` inside your Starlight folder and extract [this](https://github.com/capyb2222/Starlight-Resources) into it. It has to be named `Resources`. You can also drop the zip in as `Resources.zip` and skip extracting. Both option works.

3. Run `ServerStart.cmd`.

4. Make an account in the console:

   ```
   account create you@example.com password
   ```

   The username has to be an email.

5. [Patch the game](https://github.com/capyb2222/Starlight-Patch) and log in.

## See Other

- https://github.com/kitkat-multiverse/Starlight - The original repo.
- https://github.com/ys4e/ys-kcp - Modified version of [skywind3000/kcp](https://github.com/skywind3000/kcp) to be compatible with *a certain anime game*.
- https://gitlab.com/kitkat-multiverse - Collection of *a certain anime game*'s protocol definitions.
- https://github.com/wkavenger/hk4e-api - Reference source code for `Starlight.SDK`.
- https://github.com/Grasscutters/Grasscutter - Reference source code for `Starlight.Game`.
- https://github.com/Anime-Game-Servers/AGS_KCP - Another useful reference of modified KCP for *a certain anime game*.
- https://github.com/GrownNed/ec2b.py - Mero's python bindings for Ec2b.

---

This project is licensed under the AGPL-v3.0 License, same as upstream. See the [LICENSE](LICENSE) file for details.

## Credits

- All original contributors to [Starlight](https://github.com/kitkat-multiverse/Starlight).