using System;
using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Show;
using NewYearsParty.Core;
using UnityEngine;

namespace NewYearsParty.Adapters;

/// <summary>
/// Gives the game the material of each wallpaper and floor. It asks its own mod cache for any style whose path starts
/// with "mod:", and ours is answered here: a copy of the material it makes mod styles from, with our picture on it.
/// </summary>
internal static class PaperModel
{
    private static readonly Dictionary<int, Material> Made = new();
    private static Action<string> _log = _ => { };

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _log = log;
        hooks.Patch(typeof(PaperModel), typeof(RenovationShowManager), "GetModStyleMaterial", prefix: nameof(GiveOurs), consequence: "the mod's wallpaper and floors do not show");
    }

    private static bool GiveOurs(Config_RenovationStyle __0, ref Material? __result)
    {
        if (__0 == null || Papers.OfStyle(__0._ID_k__BackingField) is not { } paper) return true;

        try
        {
            __result = Of(paper);
        }
        catch (Exception ex)
        {
            _log($"{paper.Name.En} could not be made: {ex}");
            __result = null;
        }

        return false;
    }

    private static Material? Of(Paper paper)
    {
        if (Made.TryGetValue(paper.StyleId, out var known) && !known.WasCollected && known != null) return known;

        Material template;
        string problem;

        if (!ModMaterialFactory.TryGetRenovationTemplate((int)paper.Kind, out template, out problem) || template == null)
        {
            _log($"{paper.Name.En} has no material to copy: {problem}");

            return null;
        }

        var material = new Material(template) { name = "NewYear_" + paper.Key, hideFlags = HideFlags.HideAndDontSave };

        Put("_BaseMap", PieceModel.LoadPicture(paper.Key, PieceModel.Resource(paper.PictureFile), linear: false));
        Put("_BumpMap", ModMaterialFactory.GetNeutral(ModNeutralTexture.FlatNormal));
        Put("_MetallicGlossMap", ModMaterialFactory.GetNeutral(ModNeutralTexture.Mask));
        Put("_OcclusionMap", ModMaterialFactory.GetNeutral(ModNeutralTexture.White));

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", paper.Smoothness);

        return Made[paper.StyleId] = material;

        void Put(string map, Texture picture)
        {
            if (material.HasProperty(map)) material.SetTexture(map, picture);
        }
    }
}
