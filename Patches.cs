using System;
using System.Reflection;
using EFT.CameraControl;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace ScopeReticleRescaler
{
    /// <summary>Runs when the game puts a scope in use (scope switched / aim started).</summary>
    internal sealed class EnableOpticSightPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(OpticCameraManagerRs), nameof(OpticCameraManagerRs.EnableCurrentOpticSight));
        }

        [PatchPrefix]
        private static void Prefix()
        {
            StaticReticle.Restore();
            ScopeReticleRescalerPlugin.ForgetZoomType();
        }

        [PatchPostfix]
        private static void Postfix(OpticSight opticSight)
        {
            try
            {
                if (opticSight == null) return;
                ScopeReticleRescalerPlugin.SetActiveScope(opticSight);   // F12 menu lists this scope
                if (!opticSight.IsAdjustable)
                    StaticReticle.Apply(opticSight);
                ScopeReticleRescalerPlugin.Report(opticSight, "enabled");
            }
            catch (Exception ex)
            {
                ScopeReticleRescalerPlugin.Debug("EnableCurrentOpticSight postfix error: " + ex.Message);
            }
        }
    }

    /// <summary>Puts a static reticle back to vanilla when the scope is no longer in use.</summary>
    internal sealed class DisableOpticSightPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(OpticCameraManagerRs), nameof(OpticCameraManagerRs.DisableCurrentOpticSight));
        }

        [PatchPrefix]
        private static void Prefix()
        {
            StaticReticle.Restore();
        }
    }

    /// <summary>Runs when the game assigns a scope's reticle mesh and scale to the crosshair renderer.</summary>
    internal sealed class SetCrosshairPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(CrosshairOpticController), nameof(CrosshairOpticController.SetCrosshair));
        }

        [PatchPrefix]
        private static void Prefix()
        {
            try { CrosshairScale.Restore(); }
            catch (Exception ex) { ScopeReticleRescalerPlugin.Debug("SetCrosshair prefix error: " + ex.Message); }
        }

        [PatchPostfix]
        private static void Postfix(CrosshairOpticController __instance, OpticSight opticSight)
        {
            try
            {
                CrosshairScale.SetController(__instance);
                if (opticSight == null) return;
                CrosshairScale.Apply(ScopeReticleRescalerPlugin.EffectiveMultiplier(opticSight));
                ScopeReticleRescalerPlugin.Report(opticSight, "set crosshair");
            }
            catch (Exception ex)
            {
                ScopeReticleRescalerPlugin.Debug("SetCrosshair postfix error: " + ex.Message);
            }
        }
    }

    /// <summary>Runs every frame for variable-zoom scopes, around the game's reticle scale update.</summary>
    internal sealed class UpdateCrosshairPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ScopeZoomHandler), nameof(ScopeZoomHandler.UpdateCrosshair));
        }

        [PatchPrefix]
        private static void Prefix()
        {
            try { CrosshairScale.Restore(); }
            catch (Exception ex) { ScopeReticleRescalerPlugin.Debug("UpdateCrosshair prefix error: " + ex.Message); }
        }

        [PatchPostfix]
        private static void Postfix()
        {
            try
            {
                OpticSight os = ScopeReticleRescalerPlugin.CurrentOpticSight();
                if (os == null) return;
                CrosshairScale.Apply(ScopeReticleRescalerPlugin.EffectiveMultiplier(os));
                ScopeReticleRescalerPlugin.Report(os, "zoom update");
            }
            catch (Exception ex)
            {
                ScopeReticleRescalerPlugin.Debug("UpdateCrosshair postfix error: " + ex.Message);
            }
        }
    }
}
