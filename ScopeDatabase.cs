namespace ScopeReticleRescaler
{
    /// <summary>A vanilla scope: prefab name (lower case), display name and the config section it is listed in.</summary>
    internal sealed class ScopeDef
    {
        public readonly string Prefab;
        public readonly string Name;
        public readonly string Section;

        public ScopeDef(string prefab, string name, string section)
        {
            Prefab = prefab;
            Name = name;
            Section = section;
        }
    }

    /// <summary>Every vanilla scope with a per-scope setting. Generated from the SPT 4.1 item database; unmatched prefabs fall back to "Modded" (sorted by name).</summary>
    internal static class ScopeDatabase
    {
        public const string AssaultSection = "Scopes - Assault";
        public const string OpticSection = "Scopes - Optics";
        public const string ModdedSection = "Scopes - Modded";   // scopes not listed below, registered when first used

        public static readonly ScopeDef[] All =
        {
            new ScopeDef("scope_all_elcan_specter_os4x", "ELCAN Specter OS4x assault scope", AssaultSection),
            new ScopeDef("scope_all_elcan_specter_dr_1-4", "ELCAN SpecterDR 1x/4x scope", AssaultSection),
            new ScopeDef("scope_all_elcan_specter_dr_1-4_fde", "ELCAN SpecterDR 1x/4x scope (FDE)", AssaultSection),
            new ScopeDef("scope_g36_hensoldt_hkv_carry_handle_3x", "HK G36 Hensoldt HKV 3x carry handle", AssaultSection),
            new ScopeDef("scope_g36_hensoldt_hkv_single_optic_carry_handle_3x", "HK G36 Hensoldt HKV ZF 1.5x carry handle", AssaultSection),
            new ScopeDef("scope_base_primary_arms_compact_prism_scope_2,5x", "Kiba Arms Short Prism 2.5x scope", AssaultSection),
            new ScopeDef("scope_all_leupold_mark4_hamr", "Leupold Mark 4 HAMR 4x24 DeltaPoint hybrid assault scope", AssaultSection),
            new ScopeDef("scope_all_monstrum_compact_prism_scope_2x32", "Monstrum Tactical Compact Prism Scope 2x32", AssaultSection),
            new ScopeDef("scope_all_sig_bravo4_4x30", "SIG Sauer BRAVO4 4x30 scope", AssaultSection),
            new ScopeDef("scope_aug_steyr_stg77_optic_1,5x", "Steyr AUG A1 STG77 1.5x optic sight", AssaultSection),
            new ScopeDef("scope_aug_steyr_rail_optic_1,5x", "Steyr AUG A3 M1 1.5x optic sight", AssaultSection),
            new ScopeDef("scope_all_swampfox_trihawk_prism_scope_3x30", "SwampFox Trihawk Prism Scope 3x30", AssaultSection),
            new ScopeDef("scope_base_trijicon_acog_ta01nsn_4x32", "Trijicon ACOG TA01NSN 4x32 scope (Black)", AssaultSection),
            new ScopeDef("scope_base_trijicon_acog_ta01nsn_4x32_tan", "Trijicon ACOG TA01NSN 4x32 scope (Tan)", AssaultSection),
            new ScopeDef("scope_base_trijicon_acog_ta11_3,5x35", "Trijicon ACOG TA11D 3.5x35 scope", AssaultSection),
            new ScopeDef("scope_all_valday_ps320", "Valday PS-320 1/6x scope", AssaultSection),
            new ScopeDef("scope_base_armasight_vulcan_gen3_bravo_mg_3,5x", "Armasight Vulcan MG 3.5x Bravo night vision scope", OpticSection),
            new ScopeDef("scope_base_armasight_zeus_pro_640_2_16x50_30hz", "Armasight Zeus-Pro 640 2-8x50 30Hz thermal scope", OpticSection),
            new ScopeDef("scope_dovetail_belomo_pso_1_4x24", "BelOMO PSO-1 4x24 scope", OpticSection),
            new ScopeDef("scope_dovetail_belomo_pso_1m2_4x24", "BelOMO PSO-1M2 4x24 scope", OpticSection),
            new ScopeDef("scope_dovetail_belomo_pso_1m2_1_4x24", "BelOMO PSO-1M2-1 4x24 scope", OpticSection),
            new ScopeDef("scope_30mm_burris_fullfield_tac30_1_4x24", "Burris FullField TAC30 1-4x24 30mm riflescope", OpticSection),
            new ScopeDef("scope_base_ciklon_shakhin_37x", "Cyclone Shakhin 3.7x thermal scope", OpticSection),
            new ScopeDef("scope_30mm_eotech_vudu_1_6x24", "EOTech Vudu 1-6x24 30mm riflescope", OpticSection),
            new ScopeDef("scope_all_flir_rs32_225_9x_35_60hz", "FLIR RS-32 2.25-9x 35mm 60Hz thermal riflescope", OpticSection),
            new ScopeDef("scope_34mm_hensoldt_zf_4_16x56_ff", "Hensoldt FF 4-16x56 34mm riflescope", OpticSection),
            new ScopeDef("scope_base_kmz_1p59_3_10x", "KMZ 1P59 3-10x riflescope", OpticSection),
            new ScopeDef("scope_base_kmz_1p69_3_10x", "KMZ 1P69 3-10x riflescope", OpticSection),
            new ScopeDef("scope_30mm_leupold_mark4_lr_6,5_20x50", "Leupold Mark 4 LR 6.5-20x50 30mm riflescope", OpticSection),
            new ScopeDef("scope_35mm_leupold_mark_5hd_5_25x56_fde", "Leupold Mark 5HD 5-25x56mm 35mm riflescope (FDE)", OpticSection),
            new ScopeDef("scope_30mm_march_tactical_3-24x42", "March Tactical 3-24x42 FFP 30mm riflescope", OpticSection),
            new ScopeDef("tactical_mp155_kalashnikov_ultima_camera_thermal", "MP-155 Ultima thermal camera", OpticSection),
            new ScopeDef("scope_all_ncstar_advance_dual_optic_3_9x_42", "NcSTAR ADO P4 Sniper 3-9x42 riflescope", OpticSection),
            new ScopeDef("scope_34mm_nightforce_atacr_7_35x56", "Nightforce ATACR 7-35x56 34mm riflescope", OpticSection),
            new ScopeDef("scope_all_nightforce_nxs_2,5-10x24", "Nightforce NXS 2.5-10x24 scope", OpticSection),
            new ScopeDef("scope_base_npz_1p78_1_2,8x24", "NPZ 1P78-1 2.8x scope", OpticSection),
            new ScopeDef("scope_dovetail_npz_1p29_4x", "NPZ USP-1 Tyulpan 4x scope", OpticSection),
            new ScopeDef("scope_dovetail_npz_nspum_3,5x", "NSPU-M 3.5x dovetail night vision scope", OpticSection),
            new ScopeDef("scope_ags_npz_pag17_2,7x", "PAG-17 scope", OpticSection),
            new ScopeDef("scope_base_progress_pu_3,5x", "PU 3.5x riflescope", OpticSection),
            new ScopeDef("scope_30mm_s&b_pm_ii_1_8x24", "Schmidt & Bender PM II 1-8x24 30mm riflescope", OpticSection),
            new ScopeDef("scope_34mm_s&b_pm_ii_3_12x50", "Schmidt & Bender PM II 3-20x50 34mm riflescope", OpticSection),
            new ScopeDef("scope_34mm_s&b_pm_ii_5_25x56", "Schmidt & Bender PM II 5-25x56 34mm riflescope", OpticSection),
            new ScopeDef("scope_all_sig_sauer_echo1_thermal_reflex_sight_1_2x_30hz", "SIG Sauer ECHO1 1-2x30mm 30Hz thermal reflex scope", OpticSection),
            new ScopeDef("scope_30mm_sig_tango6t_1_6x24", "SIG Sauer TANGO6T 1-6x24 30mm riflescope", OpticSection),
            new ScopeDef("scope_all_torrey_pines_logic_t12_w_30hz", "Torrey Pines Logic T12W 30Hz thermal reflex sight", OpticSection),
            new ScopeDef("scope_base_trijicon_reap-ir", "Trijicon REAP-IR thermal scope", OpticSection),
            new ScopeDef("scope_25_4mm_vomz_pilad_4x32m", "VOMZ Pilad 4x32 25.4mm riflescope", OpticSection),
            new ScopeDef("scope_30mm_razor_hd_gen_2_1_6x24", "Vortex Razor HD Gen.2 1-6x24 30mm riflescope", OpticSection),
        };
    }
}
