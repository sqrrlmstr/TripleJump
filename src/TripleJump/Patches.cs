using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace TripleJump
{
    // (Removed GetJumpForce patch; some game versions don't expose it. Using JumpFieldPatch instead.)

    // (Removed patch for ApplyFallDamage to avoid undefined target errors across versions.)

    // Force any Character.GetFallDamage(...) methods to return 0
    [HarmonyPatch]
    internal static class NoFallDamage_GetPatch
    {
        private static List<MethodBase>? _targets;
        static bool Prepare()
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _targets = new List<MethodBase>();
            foreach (var typeName in new[] { "Character", "Player" })
            {
                var t = AccessTools.TypeByName(typeName);
                if (t == null) continue;
                foreach (var m in t.GetMethods(flags))
                {
                    if (m.Name.IndexOf("GetFallDamage", StringComparison.OrdinalIgnoreCase) >= 0 && m.ReturnType == typeof(float))
                        _targets.Add(m);
                }
            }
            if (_targets.Count == 0)
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: NoFallDamage_GetPatch: no GetFallDamage methods found; skipping");
            }
            return _targets.Count > 0;
        }
        static IEnumerable<MethodBase> TargetMethods()
        {
            return _targets != null ? _targets : Enumerable.Empty<MethodBase>();
        }
        static void Postfix(ref float __result)
        {
            if (Plugin.NoFallDamage?.Value == true)
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: Forcing GetFallDamage result to 0");
                __result = 0f;
            }
        }
    }

    // Fallback: if ApplyFallDamage isn't used, many builds mark fall hits with HitData.m_hitType == Fall.
    // When we detect a Fall hit in Character.ApplyDamage(HitData, ...), zero all damage components.
    [HarmonyPatch]
    internal static class NoFallDamage_ApplyDamagePatch
    {
        private static List<MethodBase>? _targets;
        static bool Prepare()
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _targets = new List<MethodBase>();
            var tCharacter = AccessTools.TypeByName("Character");
            if (tCharacter == null)
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: NoFallDamage_ApplyDamagePatch: Character type not found; skipping");
                return false;
            }
            foreach (var m in tCharacter.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (m.Name != "ApplyDamage") continue;
                var ps = m.GetParameters();
                if (ps.Length == 0) continue;
                if (ps[0].ParameterType.Name == "HitData")
                    _targets.Add(m);
            }
            if (_targets.Count == 0)
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: NoFallDamage_ApplyDamagePatch: no ApplyDamage(HitData) methods; skipping");
            }
            return _targets.Count > 0;
        }
        static IEnumerable<MethodBase> TargetMethods()
        {
            return _targets != null ? _targets : Enumerable.Empty<MethodBase>();
        }

        static bool Prefix(object __instance, object __0)
        {
            if (Plugin.NoFallDamage?.Value != true || __0 == null) return true;
            // If we recently clamped this character's fall, suppress any damage
            if (FallSuppress.IsSuppressed(__instance))
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log.LogInfo("TripleJump: Suppressed ApplyDamage due to recent fall clamp");
                HitDataUtils.ZeroAllDamage(__0);
                return false;
            }
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var hitTypeField = __0.GetType().GetField("m_hitType", flags);
                var hitTypeVal = hitTypeField?.GetValue(__0);
                if (hitTypeVal == null) return true;
                var isFall = string.Equals(hitTypeVal.ToString(), "Fall", StringComparison.OrdinalIgnoreCase)
                             || hitTypeVal.ToString()?.IndexOf("Fall", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isFall) return true;

                HitDataUtils.ZeroAllDamage(__0);
                if (Plugin.DebugLogging?.Value == true)
                    Plugin.Log.LogInfo("TripleJump: Zeroed fall damage via ApplyDamage(Fall) and skipped original");
                // Skip the original ApplyDamage processing for Fall
                return false;
            }
            catch
            {
                // swallow; if reflection fails, leave original behavior
                return true;
            }
        }
    }

    // Broad catch-all for fall damage: any Character/Player method named Damage or RPC_Damage with HitData
    [HarmonyPatch]
    internal static class NoFallDamage_DamageLikePatch
    {
        private static List<MethodBase>? _targets;
        static bool Prepare()
        {
            _targets = new List<MethodBase>();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var typeName in new[] { "Character", "Player" })
            {
                var t = AccessTools.TypeByName(typeName);
                if (t == null) continue;
                foreach (var m in t.GetMethods(flags))
                {
                    if (!m.Name.Contains("Damage")) continue;
                    var ps = m.GetParameters();
                    if (ps.Length == 0) continue;
                    if (ps[0].ParameterType.Name == "HitData")
                        _targets.Add(m);
                }
            }
            if (_targets.Count == 0)
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: NoFallDamage_DamageLikePatch: no Damage/RPC_Damage(HitData) found; skipping");
            }
            return _targets.Count > 0;
        }
        static IEnumerable<MethodBase> TargetMethods() => _targets != null ? _targets : Enumerable.Empty<MethodBase>();

        static bool Prefix(object __instance, object __0)
        {
            if (Plugin.NoFallDamage?.Value != true || __0 == null) return true;
            // If we recently clamped this character's fall, suppress any damage
            if (FallSuppress.IsSuppressed(__instance))
            {
                if (Plugin.DebugLogging?.Value == true) Plugin.Log.LogInfo("TripleJump: Suppressed Damage-like due to recent fall clamp");
                HitDataUtils.ZeroAllDamage(__0);
                return false;
            }
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var hitTypeField = __0.GetType().GetField("m_hitType", flags);
                var hitTypeVal = hitTypeField?.GetValue(__0)?.ToString() ?? string.Empty;
                if (hitTypeVal.IndexOf("Fall", StringComparison.OrdinalIgnoreCase) < 0) return true;

                HitDataUtils.ZeroAllDamage(__0);
                // Optional: zero push/stagger if present
                var pushField = __0.GetType().GetField("m_pushForce", flags);
                pushField?.SetValue(__0, 0f);
                var staggerField = __0.GetType().GetField("m_staggerMultiplier", flags);
                staggerField?.SetValue(__0, 0f);

                if (Plugin.DebugLogging?.Value == true)
                    Plugin.Log.LogInfo("TripleJump: Zeroed fall damage via Damage-like method and skipped original");
                // Skip original Damage/RPC_Damage processing when it's a Fall
                return false;
            }
            catch { return true; }
        }
    }

    // Fallback: if GetJumpForce doesn't exist, temporarily scale the private field m_jumpForce during Player.Jump
    [HarmonyPatch]
    internal static class JumpFieldPatch
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, float> _original = new();
        static bool Prepare()
        {
            var tPlayer = AccessTools.TypeByName("Player");
            if (tPlayer == null) { if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: JumpFieldPatch skipped: Player not found"); return false; }
            var m = AccessTools.Method(tPlayer, "Jump");
            var f = AccessTools.Field(tPlayer, "m_jumpForce");
            var ok = m != null && f != null && f.FieldType == typeof(float);
            if (!ok) { if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: JumpFieldPatch skipped: Jump method or m_jumpForce field not found"); }
            return ok;
        }

        static MethodBase? TargetMethod()
        {
            var tPlayer = AccessTools.TypeByName("Player");
            return tPlayer != null ? AccessTools.Method(tPlayer, "Jump") : null;
        }

        static void Prefix(object __instance)
        {
            try
            {
                var field = AccessTools.Field(__instance.GetType(), "m_jumpForce");
                if (field == null || field.FieldType != typeof(float)) return;
                var id = __instance.GetHashCode();
                if (!_original.ContainsKey(id))
                {
                    var cur = (float)field.GetValue(__instance)!;
                    _original[id] = cur;
                    var mult = Plugin.JumpMultiplier?.Value ?? 3f;
                    field.SetValue(__instance, cur * mult);
                }
            }
            catch { }
        }

        static void Postfix(object __instance)
        {
            try
            {
                var field = AccessTools.Field(__instance.GetType(), "m_jumpForce");
                if (field == null || field.FieldType != typeof(float)) return;
                var id = __instance.GetHashCode();
                if (_original.TryRemove(id, out var orig))
                {
                    field.SetValue(__instance, orig);
                }
            }
            catch { }
        }
    }

    // Physics-based fallback: clamp player's downward velocity to avoid triggering fall damage
    [HarmonyPatch]
    internal static class ClampFallSpeedPatch
    {
    private static float _lastLogTime;
        private static MethodBase? _target;
        static bool Prepare()
        {
            // Prefer Player.FixedUpdate; fallback to Character.FixedUpdate
            var tPlayer = AccessTools.TypeByName("Player");
            var m = tPlayer != null ? AccessTools.Method(tPlayer, "FixedUpdate") : null;
            if (m != null) { _target = m; return true; }
            var tCharacter = AccessTools.TypeByName("Character");
            var m2 = tCharacter != null ? AccessTools.Method(tCharacter, "FixedUpdate") : null;
            if (m2 != null) { _target = m2; return true; }
            if (Plugin.DebugLogging?.Value == true) Plugin.Log?.LogInfo("TripleJump: ClampFallSpeedPatch: no FixedUpdate found; skipping");
            return false;
        }
        static MethodBase? TargetMethod()
        {
            return _target;
        }

        static void Prefix(object __instance)
        {
            if (Plugin.NoFallDamage?.Value != true) return;
            try
            {
                // Only affect Player instances
                if (__instance.GetType().Name != "Player") return;

                var bodyField = AccessTools.Field(__instance.GetType(), "m_body");
                if (bodyField == null) return;
                if (bodyField.GetValue(__instance) is not Rigidbody body) return;

                var v = body.velocity;
                var cfg = Plugin.ClampMaxDownSpeed?.Value ?? 3.5f;
                var maxDown = -Mathf.Abs(cfg);
                if (v.y < maxDown)
                {
                    body.velocity = new Vector3(v.x, maxDown, v.z);
                    // Mark a short suppression window for this character to catch any immediate impact damage
                    FallSuppress.MarkSuppressed(__instance, 0.75f);
            if (Plugin.DebugLogging?.Value == true)
                    {
                        // Throttle debug logs
                        if (Time.time - _lastLogTime > 1f)
                        {
                Plugin.Log.LogInfo($"TripleJump: Clamped fall speed from {v.y:F2} to {maxDown:F2}");
                            _lastLogTime = Time.time;
                        }
                    }
                }
            }
            catch { }
        }
    }

    internal static class FallSuppress
    {
        private static readonly ConcurrentDictionary<int, float> _until = new();

        public static void MarkSuppressed(object instance, float seconds)
        {
            var id = instance.GetHashCode();
            _until[id] = Time.time + Mathf.Max(0.1f, seconds);
        }

        public static bool IsSuppressed(object instance)
        {
            var id = instance.GetHashCode();
            if (_until.TryGetValue(id, out var until))
            {
                if (Time.time <= until) return true;
                _until.TryRemove(id, out _);
            }
            return false;
        }
    }

    internal static class HitDataUtils
    {
        public static void ZeroAllDamage(object hitData)
        {
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var damageField = hitData.GetType().GetField("m_damage", flags);
                var damageObj = damageField?.GetValue(hitData);
                if (damageObj == null) return;
                foreach (var f in damageObj.GetType().GetFields(flags))
                {
                    if (f.FieldType == typeof(float)) f.SetValue(damageObj, 0f);
                }
            }
            catch { }
        }
    }
}
