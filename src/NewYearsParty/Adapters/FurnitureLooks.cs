using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using NewYearsParty.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NewYearsParty.Adapters;

/// <summary>
/// The festive looks for the game's furniture. They sit in the Renovation tab next to the game's Christmas ones, under
/// ids of our own, so they need no DLC. A look is a copy of the stock prefab with new paint and our ornaments on it.
/// </summary>
internal static class FurnitureLooks
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";

    private static readonly Dictionary<FurnitureLook, GameObject> Built = new();
    private static readonly HashSet<FurnitureLook> Failed = new();
    private static readonly HashSet<FurnitureLook> OnThisMap = new();
    private static Action<string> _log = _ => { };
    private static Transform? _holder;

    private static bool IsOffered => Options.HasLooks && !Options.IsUninstalling;

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "the New Year furniture looks do not work";

        _log = log;

        var isReady = hooks.Patch(typeof(FurnitureLooks), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurs), consequence: ifMissed);

        isReady &= hooks.Patch(typeof(FurnitureLooks), typeof(ConfigManager), "GetFurnitureSkinResName", prefix: nameof(ResNameOf), consequence: ifMissed);
        isReady &= hooks.Patch(typeof(FurnitureLooks), typeof(ConfigManager), "CanFurnitureUseSkin", prefix: nameof(CanUse), consequence: ifMissed);
        isReady &= hooks.Patch(typeof(FurnitureLooks), typeof(ConfigManager), "IsDlcSkinId", prefix: nameof(IsKnown), consequence: ifMissed);

        // Without all of these a look could be picked but not shown, so it is not offered.
        if (!isReady) return;

        hooks.Patch(typeof(FurnitureLooks), typeof(FurnitureSkinManager), "GetAvailableSkins", postfix: nameof(Offer), consequence: ifMissed);
        hooks.Patch(typeof(FurnitureLooks), typeof(ConfigManager), "GetFurnitureSkinName", prefix: nameof(NameOf), consequence: "the New Year furniture looks show a number for a name");
        hooks.Patch(typeof(FurnitureLooks), typeof(ConfigManager), "HasFurnitureSkins", postfix: nameof(HasSome), consequence: "furniture that cannot be dyed may not open for a New Year look");
        hooks.Patch(typeof(FurnitureLooks), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloading), consequence: "maps with New Year looks may load slower");
        hooks.Patch(typeof(FurnitureLooks), typeof(BattleShowWorld), "Initialize", new[] { typeof(GameSaveData), typeof(GameMode) }, prefix: nameof(BuildWhileLoading), consequence: "New Year looks are built when the game first shows them");
    }

    /// <summary>Puts every piece of furniture that wears one of our looks back to its normal one, and says how many.</summary>
    public static int TakeOffAll(BattleLogicWorld? world)
    {
        if (world?._AgentManager?.GetAllFurnitures() is not { } all) return 0;

        var count = 0;

        foreach (var furniture in all)
        {
            if (furniture == null || Looks.Theme(furniture.SkinId) == null) continue;

            furniture.SetSkinId(0, false);
            count++;
        }

        return count;
    }

    private static string? StockResName(ConfigManager config, int furnitureId) =>
        config._Config_Furniture_Dict is { } rows && rows.TryGetValue(furnitureId, out var row) && row != null ? row._ResName_k__BackingField : null;

    private static bool ResNameOf(ConfigManager __instance, int __0, int __1, ref string __result)
    {
        if (Looks.Theme(__1) == null || Looks.Of(StockResName(__instance, __0), __1) is not { } look) return true;

        __result = look.ResName;

        return false;
    }

    private static bool CanUse(ConfigManager __instance, int __0, int __1, ref bool __result)
    {
        if (Looks.Theme(__1) == null) return true;

        // The game asks this for each saved look when it loads a home. While the looks are off, no is the answer that
        // gives the furniture its normal look.
        __result = IsOffered && Looks.Of(StockResName(__instance, __0), __1) != null;

        return false;
    }

    private static bool IsKnown(int __0, ref bool __result)
    {
        if (Looks.Theme(__0) == null) return true;

        __result = true;

        return false;
    }

    private static bool NameOf(int __0, ref string __result)
    {
        if (Looks.Theme(__0) is not { } theme) return true;

        __result = theme.Name.Pick(GameLanguage.IsChinese());

        return false;
    }

    private static void Offer(int __0, ref Il2CppSystem.Collections.Generic.List<int> __result)
    {
        if (!IsOffered || GameSingleton.Existing<ConfigManager>() is not { } config || StockResName(config, __0) is not { } stock) return;

        Il2CppSystem.Collections.Generic.List<int>? longer = null;

        foreach (var theme in Looks.Themes)
        {
            if (Looks.Of(stock, theme.SkinId) == null) continue;

            // The game may hand out one shared empty list, so ours go on a copy.
            if (longer == null)
            {
                longer = new Il2CppSystem.Collections.Generic.List<int>();

                if (__result != null)
                    foreach (var id in __result) longer.Add(id);
            }

            longer.Add(theme.SkinId);
        }

        if (longer != null) __result = longer;
    }

    private static void HasSome(ConfigManager __instance, int __0, ref bool __result)
    {
        if (!__result && IsOffered && Looks.Of(StockResName(__instance, __0), Looks.Themes[0].SkinId) != null) __result = true;
    }

    private static FurnitureLook? LookAt(string? path) =>
        path != null && path.StartsWith(Folder, StringComparison.Ordinal) ? Looks.OfResName(path[Folder.Length..]) : null;

    private static bool GiveOurs(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        __result = Get(look) ?? BattleResource.LoadPrefabWithFallback(Folder + look.Furniture.ResName);

        return false;
    }

    /// <summary>The game preloads the prefabs a map uses from its bundles, and ours are in none. They are built instead.</summary>
    private static bool SkipPreloading(string __1)
    {
        if (LookAt(__1) is not { } look) return true;

        OnThisMap.Add(look);

        return false;
    }

    private static void BuildWhileLoading()
    {
        foreach (var look in OnThisMap) Get(look);

        OnThisMap.Clear();
    }

    private static GameObject? Get(FurnitureLook look)
    {
        if (Built.TryGetValue(look, out var known) && known != null && !known.WasCollected) return known;

        if (Failed.Contains(look)) return null;

        GameObject? copy = null;

        try
        {
            var stock = BattleResource.LoadPrefabWithFallback(Folder + look.Furniture.ResName);

            if (stock == null) throw new InvalidOperationException("the game has no " + look.Furniture.ResName);

            copy = Object.Instantiate(stock, Holder());
            copy.name = look.ResName;
            Dress(copy, look, PieceFile.Read(PieceModel.Resource(look.ModelFile)));

            return Built[look] = copy;
        }
        catch (Exception ex)
        {
            _log($"the {look.Theme.Name.En} look for the {look.Furniture.Key} could not be built, so it shows its normal look: {ex}");

            if (copy != null) Object.DestroyImmediate(copy);

            Failed.Add(look);

            return null;
        }
    }

    private static Transform Holder()
    {
        if (_holder != null && !_holder.WasCollected) return _holder;

        var holder = new GameObject("NewYearsParty looks");

        holder.SetActive(false);
        Object.DontDestroyOnLoad(holder);

        return _holder = holder.transform;
    }

    private static void Dress(GameObject copy, FurnitureLook look, PieceFile model)
    {
        var root = copy.transform;
        var renderers = copy.GetComponentsInChildren<Renderer>(true);
        var plain = renderers.Select(renderer => renderer.sharedMaterial).FirstOrDefault(IsPlain) ?? throw new InvalidOperationException("the stock prefab has no plain material to copy");

        Paint(renderers, look, model);

        // The dyes would paint over ours.
        if (copy.GetComponent<FurnitureDyePalette>() is { } palette && palette != null) Object.DestroyImmediate(palette);

        if (model.Meshes.Count == 0) return;

        var materials = PieceModel.Materials(plain, look.Part, 1f, model);
        var layer = renderers.Length > 0 ? renderers[0].gameObject.layer : copy.layer;
        var ornaments = new GameObject(PieceModel.ModelName) { layer = layer };
        var scale = root.lossyScale;

        ornaments.transform.SetParent(root, false);
        ornaments.transform.localScale = new UnityEngine.Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        var animator = copy.GetComponent<ModelAnimator>();
        var list = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

        if (animator != null && animator.Renderers != null)
            foreach (var renderer in animator.Renderers) list.Add(renderer);

        foreach (var mesh in model.Meshes)
        {
            var name = mesh.Kind.ToString();

            list.Add(PieceModel.MakeMesh(ornaments.transform, name, PieceModel.NewMesh($"{look.Part}_{name}", mesh), materials[mesh.Kind], layer));
        }

        // The game lights up and fades the renderers in this list.
        if (animator != null) animator.Renderers = list;
    }

    private static void Paint(IEnumerable<Renderer> renderers, FurnitureLook look, PieceFile model)
    {
        var paint = model.Pictures.FirstOrDefault(picture => picture.Key.StartsWith("paint:", StringComparison.Ordinal)).Value ?? throw new InvalidOperationException("the look has no paint");
        var picture = PieceModel.LoadPicture(look.Part + "_Paint", paint, linear: false);
        var painted = new Dictionary<IntPtr, Material>();

        foreach (var renderer in renderers)
        {
            var stock = renderer.sharedMaterial;

            if (stock == null || !stock.name.Contains(look.Furniture.Material, StringComparison.Ordinal)) continue;

            if (!painted.TryGetValue(stock.Pointer, out var material))
            {
                material = new Material(stock) { name = stock.name, hideFlags = HideFlags.DontUnloadUnusedAsset };

                foreach (var map in new[] { "_BaseMap", "_MainTex" })
                    if (material.HasProperty(map)) material.SetTexture(map, picture);

                painted[stock.Pointer] = material;
            }

            renderer.sharedMaterial = material;
        }

        if (painted.Count == 0) throw new InvalidOperationException($"no material of the stock prefab is called {look.Furniture.Material}");
    }

    private static bool IsPlain(Material? material) =>
        material != null && material.renderQueue <= (int)RenderQueue.GeometryLast && !material.name.Contains("Glass", StringComparison.Ordinal);
}
