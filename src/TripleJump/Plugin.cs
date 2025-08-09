using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace TripleJump
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "sqrrlmstr.triplejump";
        public const string PluginName = "SqrrlMstr's TripleJump";
        public const string PluginVersion = "1.1.0";

        internal static ManualLogSource Log = null!;
        private Harmony? _harmony;

    internal static ConfigEntry<float>? JumpMultiplier;
    internal static ConfigEntry<bool>? NoFallDamage;
    internal static ConfigEntry<bool>? DebugLogging;
    internal static ConfigEntry<float>? ClampMaxDownSpeed;

        private void Awake()
        {
            Log = Logger;
            JumpMultiplier = Config.Bind(
                "General",
                "JumpMultiplier",
                3.0f,
                "Multiplier applied to jump force (default 3.0)"
            );
            NoFallDamage = Config.Bind(
                "General",
                "NoFallDamage",
                true,
                "If true, fall damage is removed"
            );
            DebugLogging = Config.Bind(
                "Debug",
                "DebugLogging",
                false,
                "Enable extra debug logs from TripleJump patches"
            );
            ClampMaxDownSpeed = Config.Bind(
                "Advanced",
                "ClampMaxDownSpeed",
                6.0f,
                "Maximum downward speed (m/s) when clamping is active; smaller = safer from fall damage"
            );
            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();
            Log.LogInfo($"{PluginName} {PluginVersion} loaded");
            // Emit current config so it's visible in Info-level logs
            try
            {
                Log.LogInfo($"Config: JumpMultiplier={JumpMultiplier?.Value:F2}, NoFallDamage={NoFallDamage?.Value}, DebugLogging={DebugLogging?.Value}, ClampMaxDownSpeed={ClampMaxDownSpeed?.Value:F2}");
            }
            catch { }
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }
}
