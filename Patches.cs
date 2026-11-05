using System;
using System.Reflection;
using EFT.CameraControl;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace ScopeReticleRescaler
{
    /// <summary>Runs after the game assigns a scope to the reticle renderer (scope switched / aim started).</summary>
    internal sealed class SetOpticSightPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(OpticRetrice), "SetOpticSight");
        }

        [PatchPostfix]
        private static void Postfix(OpticRetrice __instance, OpticSight opticSight)
        {
            try
            {
                TextureReticle.Restore();
                if (opticSight == null) return;

                ScopeReticleRescalerPlugin.SetActiveScope(opticSight);   // F12 menu lists this scope

                if (!__instance.CanUpdate)
                {
                    TextureReticle.Apply(opticSight);   // texture-reticle scope
                    return;
                }

                if (ScopeReticleRescalerPlugin.IsVariableZoom(opticSight))
                    return;   // handled by UpdateTransformPatch

                ScopeReticleRescalerPlugin.ApplyStatic(__instance, opticSight);
            }
            catch (Exception ex)
            {
                ScopeReticleRescalerPlugin.Debug("SetOpticSight postfix error: " + ex.Message);
            }
        }
    }

    /// <summary>Runs every frame for variable-zoom scopes, after the game recomputes the reticle scale.</summary>
    internal sealed class UpdateTransformPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(OpticRetrice), "UpdateTransform");
        }

        [PatchPostfix]
        private static void Postfix(OpticRetrice __instance, OpticSight opticSight)
        {
            try
            {
                if (opticSight == null) return;
                float m = ScopeReticleRescalerPlugin.OwnMultiplier(opticSight);
                if (Mathf.Approximately(m, 1f)) return;
                ScopeReticleRescalerPlugin.SetScale(__instance, ScopeReticleRescalerPlugin.GetScale(__instance) * m);
            }
            catch (Exception ex)
            {
                ScopeReticleRescalerPlugin.Debug("UpdateTransform postfix error: " + ex.Message);
            }
        }
    }
}
