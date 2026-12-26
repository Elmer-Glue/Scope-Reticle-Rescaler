using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.CameraControl;
using UnityEngine;

namespace ScopeReticleRescaler
{
    /// <summary>
    /// Scales the reticle of vanilla (PiP) scopes, with a master setting and one setting per scope.
    ///
    /// How SPT 5.0 draws reticles (inferred from the IL2CPP interop assemblies):
    ///   - Adjustable scopes: CrosshairOpticController.SetCrosshair(os) assigns the ScopeReticle mesh and
    ///     ScopeZoomHandler.UpdateCrosshair() updates it; RenderStack's CrosshairFeature draws it with its
    ///     _scale field, which we multiply (see <see cref="CrosshairScale"/>).
    ///   - Other scopes: CrosshairEffect draws OpticSight.Mesh / Material directly
    ///     (see <see cref="StaticReticle"/>).
    ///
    /// Multipliers: static scopes use master x own setting; variable scopes use only their own setting.
    /// </summary>
    [BepInPlugin("com.scopereticlerescaler", "Scope Reticle Rescaler", Version)]
    [BepInDependency("com.sptushonka.core")]
    public sealed class ScopeReticleRescalerPlugin : BasePlugin
    {
        public const string Version = "2.0.0";

        internal static new ManualLogSource Log;
        internal static ConfigEntry<float> ReticleScale;
        internal static ConfigEntry<bool> DebugLogging;

        private static ConfigFile _config;

        // prefab name -> that scope's setting
        private static readonly Dictionary<string, ConfigEntry<float>> ScopeEntries = new Dictionary<string, ConfigEntry<float>>();
        // scopes that are not in ScopeDatabase (modded): display name -> setting, created when first used
        private static readonly Dictionary<string, ConfigEntry<float>> ModdedEntries = new Dictionary<string, ConfigEntry<float>>();
        // OpticSight instance id -> resolved setting (null = no match); keeps per-frame lookups cheap
        private static readonly Dictionary<int, ConfigEntry<float>> OpticLookup = new Dictionary<int, ConfigEntry<float>>();
        // every per-scope setting -> its ConfigurationManager tags (used to hide it from the F12 menu)
        private static readonly Dictionary<ConfigEntry<float>, ConfigurationManagerAttributes> ScopeTags = new Dictionary<ConfigEntry<float>, ConfigurationManagerAttributes>();
        // setting of the scope that was last put in use (aimed through / switched to)
        private static ConfigEntry<float> _activeEntry;

        // ---------------------------------------------------------------- lifecycle

        public override void Load()
        {
            Log = base.Log;
            _config = Config;
            BindSettings();

            try
            {
                new EnableOpticSightPatch().Enable();
                new DisableOpticSightPatch().Enable();
                new SetCrosshairPatch().Enable();
                new UpdateCrosshairPatch().Enable();
            }
            catch (Exception ex)
            {
                Log.LogError("Failed to apply patches (game version mismatch?): " + ex);
                return;
            }

            if (IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fiodor.pipdisabler"))
                Log.LogWarning("PiP-Disabler is installed; it draws reticles itself, so this mod will have little or no effect on scopes it handles.");

            Log.LogInfo("Scope Reticle Rescaler " + Version + " loaded.");
        }

        private void BindSettings()
        {
            ReticleScale = Config.Bind("General", "Reticle Scale", 1f,
                new ConfigDescription(
                    "Master multiplier for the reticle size on every scope (bigger number = bigger reticle). " +
                    "Each scope also has its own Reticle Scale in the 'Scopes' sections; the two are multiplied. " +
                    "To keep this menu short, only the scope you used last and scopes whose value you changed are listed there " +
                    "(modded scopes are added to 'Scopes - Modded' the first time you use them). " +
                    "Variable-zoom scopes ignore this master value and use only their own setting. " +
                    "Texture-reticle scopes (ACOGs) scale only the reticle image, leaving the lens mask alone; " +
                    "mesh-reticle scopes scale the reticle mesh. 1 = vanilla.",
                    new AcceptableValueRange<float>(0.25f, 3f)));
            ReticleScale.SettingChanged += OnSettingChanged;

            foreach (var def in ScopeDatabase.All)
            {
                ScopeEntries[def.Prefab] = BindScope(def.Section, def.Name,
                    "Reticle size for this scope only (1 = vanilla). Multiplied with the master 'Reticle Scale' on " +
                    "non-variable scopes; variable-zoom scopes use only this value. " +
                    "Only shown while this is the scope you used last or its value is not 1.");
            }

            // Own section so it sorts last in the config menu.
            DebugLogging = Config.Bind("Troubleshooting", "Debug Logging", false,
                new ConfigDescription(
                    "Log which scopes are scaled, and for scopes with texture reticles the lens shader properties.",
                    null, new ConfigurationManagerAttributes { IsAdvanced = true }));
        }

        /// <summary>Binds one per-scope setting and registers its F12 visibility tag.</summary>
        private static ConfigEntry<float> BindScope(string section, string key, string description)
        {
            var tags = new ConfigurationManagerAttributes();
            var entry = _config.Bind(section, key, 1f,
                new ConfigDescription(description, new AcceptableValueRange<float>(0.25f, 3f), tags));
            entry.SettingChanged += OnSettingChanged;
            ScopeTags[entry] = tags;
            tags.Browsable = ShouldShow(entry);
            return entry;
        }

        /// <summary>Listed in the F12 menu only if it is the scope in use or has been edited.</summary>
        private static bool ShouldShow(ConfigEntry<float> entry)
        {
            return entry == _activeEntry || !Mathf.Approximately(entry.Value, 1f);
        }

        /// <summary>
        /// Called when a scope is put in use. Makes its setting the "current" one and refreshes which settings
        /// the F12 menu lists (ConfigurationManager reads the tags each time the window is opened).
        /// A setting you just edited stays listed until the next scope change, even if you set it back to 1.
        /// </summary>
        internal static void SetActiveScope(OpticSight os)
        {
            if (os == null) return;
            _activeEntry = FindScopeEntry(os);
            foreach (var kv in ScopeTags)
                kv.Value.Browsable = ShouldShow(kv.Key);
        }

        private static void OnSettingChanged(object sender, EventArgs e)
        {
            try { ReapplyToCurrentOptic(); }
            catch (Exception ex) { Debug("Reapply failed: " + ex.Message); }
        }

        internal static void Debug(string msg)
        {
            if (DebugLogging != null && DebugLogging.Value) Log.LogInfo("[Scope Reticle Rescaler] " + msg);
        }

        private static readonly HashSet<(int, string)> Reported = new HashSet<(int, string)>();

        /// <summary>With Debug Logging on, logs once per scope and step how a scope was handled.</summary>
        internal static void Report(OpticSight os, string step)
        {
            if (!DebugLogging.Value || !Reported.Add((os.GetInstanceID(), step))) return;

            var mat = os.Material;
            Log.LogInfo("Scope '" + os.name + "' " + step + ": adjustable=" + os.IsAdjustable +
                        ", variable zoom=" + IsVariableZoom(os) + ", multiplier=" + EffectiveMultiplier(os).ToString("F3") +
                        ", shader=" + (mat == null ? "none" : mat.shader.name) +
                        ", crosshair " + CrosshairScale.Describe());
        }

        // ---------------------------------------------------------------- multipliers

        /// <summary>
        /// This scope's own setting, matched by prefab name on the scope object or its parents (cached).
        /// A scope that is not in the database gets a new setting in the "Scopes - Modded" section.
        /// </summary>
        private static ConfigEntry<float> FindScopeEntry(OpticSight os)
        {
            int id = os.GetInstanceID();
            ConfigEntry<float> entry;
            if (OpticLookup.TryGetValue(id, out entry)) return entry;

            string first = null;
            for (Transform t = os.transform; t != null && entry == null; t = t.parent)
            {
                string n = t.name.Replace("(Clone)", "").Trim();
                if (first == null) first = n;
                ScopeEntries.TryGetValue(n.ToLowerInvariant(), out entry);
            }
            if (entry == null) entry = GetModdedEntry(first);
            OpticLookup[id] = entry;
            return entry;
        }

        private static ConfigEntry<float> GetModdedEntry(string objectName)
        {
            string key = CleanKey(objectName);
            ConfigEntry<float> entry;
            if (ModdedEntries.TryGetValue(key, out entry)) return entry;

            try
            {
                entry = BindScope(ScopeDatabase.ModdedSection, key,
                    "Reticle size for this scope only (1 = vanilla). Scope not in the vanilla list (modded); " +
                    "listed here once it has been used. Multiplied with the master 'Reticle Scale' on non-variable " +
                    "scopes; variable-zoom scopes use only this value. " +
                    "Only shown while this is the scope you used last or its value is not 1.");
                ModdedEntries[key] = entry;
                _config.Save();
                Debug("registered setting for unlisted scope '" + key + "'.");
            }
            catch (Exception ex)
            {
                Debug("could not register setting for '" + key + "': " + ex.Message);
            }
            return entry;
        }

        /// <summary>Config keys cannot contain = \n \t " ' [ ] \ ; the game's "(Clone)" suffix is dropped.</summary>
        private static string CleanKey(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (name ?? "").Replace("(Clone)", ""))
                if ("=\n\t\"'[]\\".IndexOf(c) < 0) sb.Append(c);
            string key = sb.ToString().Trim();
            return key.Length == 0 ? "Unknown scope" : key;
        }

        /// <summary>Only the scope's own setting (used for variable-zoom scopes; cheap enough to call every frame).</summary>
        internal static float OwnMultiplier(OpticSight os)
        {
            var own = FindScopeEntry(os);
            return own != null ? own.Value : 1f;
        }

        /// <summary>Static / texture scopes: master x own. Variable-zoom scopes: own only.</summary>
        internal static float EffectiveMultiplier(OpticSight os)
        {
            float own = OwnMultiplier(os);
            return IsVariableZoom(os) ? own : ReticleScale.Value * own;
        }

        private static int _zoomTypeId;
        private static bool _zoomTypeKnown, _zoomTypeVariable;

        /// <summary>The scope may have been moved to another weapon since it was last used.</summary>
        internal static void ForgetZoomType()
        {
            _zoomTypeKnown = false;
        }

        /// <summary>Remembered for the last scope asked about, because this is called every frame.</summary>
        internal static bool IsVariableZoom(OpticSight os)
        {
            if (os == null) return false;
            int id = os.GetInstanceID();
            if (!_zoomTypeKnown || id != _zoomTypeId)
            {
                _zoomTypeVariable = FindZoomHandler(os);
                _zoomTypeId = id;
                _zoomTypeKnown = true;
            }
            return _zoomTypeVariable;
        }

        private static bool FindZoomHandler(OpticSight os)
        {
            if (os.GetComponentInParent<ScopeZoomHandler>() != null) return true;
            if (os.GetComponentInChildren<ScopeZoomHandler>(true) != null) return true;

            Transform root = os.transform;
            while (root.parent != null && root.parent.GetComponent<OpticSight>() == null && root.parent.childCount < 8)
                root = root.parent;
            return root.parent != null && root.parent.GetComponentInChildren<ScopeZoomHandler>(true) != null;
        }

        // ---------------------------------------------------------------- applying

        internal static OpticSight CurrentOpticSight()
        {
            if (!CameraManager.Exist) return null;
            var ocm = CameraManager.Instance.OpticCameraManager;
            return ocm == null ? null : ocm.CurrentOpticSight;
        }

        /// <summary>Re-applies settings to the scope currently in use (after a config change).</summary>
        private static void ReapplyToCurrentOptic()
        {
            OpticSight os = CurrentOpticSight();
            if (os == null) return;

            // the same two steps as when the scope is put in use (see Patches.cs)
            CrosshairScale.Apply(EffectiveMultiplier(os));
            if (!os.IsAdjustable)
                StaticReticle.Apply(os);
        }
    }

    /// <summary>Read by name by BepInEx ConfigurationManager: hides a setting (Browsable) or marks it advanced.</summary>
    internal sealed class ConfigurationManagerAttributes
    {
        public bool? IsAdvanced;
        public bool? Browsable;   // false = hidden from the menu
    }
}
