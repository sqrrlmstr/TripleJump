SqrrlMstr's TripleJump (v1.1.0)

Overview
- Triple your jump height (adjustable) and prevent fall damage in Valheim.
- Built for BepInEx 5 (Valheim pack) and Harmony.

Installation (Manual)
1) Install BepInEx (Valheim) if not already installed.
2) Copy the contents of this archive to your Valheim folder:
   - BepInEx\plugins\TripleJump\TripleJump.dll
   - (optional) BepInEx\config\sqrrlmstr.triplejump.cfg
3) Launch the game once to generate the config if not present.

Installation (Vortex)
- Import the archive; it should deploy to BepInEx/plugins/TripleJump.

Configuration
- Config file: BepInEx\config\sqrrlmstr.triplejump.cfg
  - General.JumpMultiplier (float, default 3.0): scales jump force.
  - General.NoFallDamage (bool, default true): disable fall damage.
  - Advanced.ClampMaxDownSpeed (float, default 6.0): max downward speed when clamping is active.
  - Debug.DebugLogging (bool, default false): verbose logging for troubleshooting.

Compatibility
- Tested on Valheim 0.220.5.
- Designed to work alongside common mods; if another mod applies fixed fall damage, this plugin now suppresses it.

Uninstall
- Remove BepInEx\plugins\TripleJump\TripleJump.dll
- (optional) Remove BepInEx\config\sqrrlmstr.triplejump.cfg

Support
- Report issues with your LogOutput.log and config values.

Changelog
- 1.1.0: Robust fall damage suppression window; improved logging; default clamp raised to 6.0.
- 1.0.0: Default base plugin created.