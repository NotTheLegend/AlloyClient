<p align="center">
  <img src="./LOGO.png" alt="Alloy" height="200">
</p>
<p align="center">
Alloy Client is a Realm of the Mad God client for the private server community. Meant for anyone who wants to play around with a few friends, learn how it works, and/or maybe start their own game project in the private server space.
</p>

## Introduction
Alloy Client is the required game client for the [Alloy Server](https://github.com/Zolmex/alloy-server), 
these projects are meant to run together out of the box.\
It is built from scratch on top of OpenTK, with its own audio engine, content pipeline, and UI library, rather than on an existing game framework..

## Progress
> [!WARNING]
> **Still in development**\
> The main parts of the game are in: realms, dungeons, abilities, trading, guilds, parties and a map editor.
> What's planned next is in [TODO.md](./TODO.md).
>
> Updates can include breaking changes. If you're making your own game with it, work on your own fork or branch, and always
> update the client and the server together.

### Modules (`Alloy.*`)
- info can be found [Here](./README_MODULES.md)

### Build Requirements
- All platforms
  - [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- Linux:
    - Wine (Requirement for font atlas in content builder)

### Run Requirements
- [.NET 10 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- OpenGL 4.6 support

### Build & Run
<!-- TODO: link the setup video here -->
The client needs [Alloy Server](https://github.com/Zolmex/alloy-server) running to log in and play. Its README explains how to start it.

```pwsh
# 1. Clone it, in the same folder as alloy-server
git clone https://github.com/NotTheLegend/AlloyClient.git

# 2. Build the whole solution, not only the AlloyClient project
cd AlloyClient
dotnet build AlloyTk.sln

# 3. Start the client from the folder it was built in
cd AlloyClient/bin/Debug/net10.0
./AlloyClient
```

Building also converts the fonts, models and images that the client loads. That's the step that needs Wine on Linux.

# Credits
### Versions
`VERSION.txt` has MAJOR.MINOR, change it by hand. PATCH is the number of commits since that file last changed, the build counts them.
The server only lets in clients with its same MAJOR.MINOR.

The addresses in `AlloyClient/Settings.cs` are for development.
If you're making your own game, change `LocalFolderName` there too, it's where accounts and settings are saved. Games with the same one share them.

#### Lead Developers
- [Link](https://github.com/NotTheLegend)
#### With help from
- [Zolmex](https://github.com/Zolmex)
- [HaloC](https://github.com/HaloCelsius)
- [Animus](https://github.com/animusDS)
#### With minor contributions from
* [Cuckson](https://github.com/Cuckson)
* [patpot](https://github.com/patpot)
* [xWass](https://github.com/xWass)
* runes
* [minuie](https://github.com/minuie)
#### Special thanks to
* [Slendergo](https://github.com/Slendergo/)
* akseli
#### Music
By Kevin MacLeod ([incompetech.com](https://incompetech.com)), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) and converted to ogg:
"8bit Dungeon Level", "Adventures in Adventureland", "Casa Bossa Nova", "Final Battle of the Dark Wizards", "Five Armies", "Folk Round", "Full On", "Ibn Al-Noor", "Lobby Time", "Medusa", "Mystic Force", "Perigrine Grandeur", "Stormfront"

## License
AlloyClient code is released under the **MIT License**. See [`LICENSE`](./LICENSE) for the full text.