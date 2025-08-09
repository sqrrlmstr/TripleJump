# TripleJump (Valheim BepInEx Mod)

A simple BepInEx plugin that triples your jump strength and prevents fall damage in Valheim.

## Requirements
- Windows
- Valheim (Steam)
- BepInEx pack for Valheim (place in your Valheim folder)
- .NET SDK 8.0 (or Visual Studio 2022 with .NET 8 workload)

## Build
You need your Valheim install path so the project can reference the game assemblies. Either set an environment variable or pass it to the script.

Common path:
`C:\Program Files (x86)\Steam\steamapps\common\Valheim`

Option A — run the provided script (recommended):

```powershell
# from repo root
./scripts/build.ps1 -ValheimDir "C:\Program Files (x86)\Steam\steamapps\common\Valheim"
```

Option B — set VALHEIM_DIR then build with dotnet:

```powershell
$env:VALHEIM_DIR = "C:\Program Files (x86)\Steam\steamapps\common\Valheim"
dotnet build .\src\TripleJump\TripleJump.csproj -c Release
```

In VS Code, you can also run the task "Build TripleJump".

The plugin DLL will be at `src/TripleJump/bin/Release/TripleJump.dll` and is auto-copied to `BepInEx/plugins` if `VALHEIM_DIR` is set or passed.

## Install
Copy the DLL into your Valheim BepInEx plugins folder, typically:
```
<SteamLibrary>\steamapps\common\Valheim\BepInEx\plugins\TripleJump.dll
```

Launch the game. You should jump higher and never take fall damage.

## Notes
- This mod uses Harmony patches on Player/Character to adjust jump force and intercept fall damage calculation. It reflects targets to be resilient across game updates.
- Config file will be created at `BepInEx/config/sqrrlmstr.triplejump.cfg`:
	- `JumpMultiplier` (float, default 3.0)
	- `NoFallDamage` (bool, default true)
- Client-side; works in single-player and most servers that don't override fall damage server-side.

## Uninstall
Remove the DLL from the `BepInEx\plugins` folder.
