using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using ExiledToolkit.Game;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using NewYearsParty.Core;
using DecorSpot = HomeDecor.Core.DecorSpot;
using Object = UnityEngine.Object;

namespace NewYearsParty.Adapters;

/// <summary>
/// Gives each piece its own model. Home Decor adds its furniture row, which names a prefab the game does not have. When
/// the game asks for it, it gets a copy of a stock wall light, so every part the game looks for is there: the collider,
/// the bar over the piece and the sounds. The stock meshes are swapped for the piece's, built from the model file inside
/// the DLL. If a model cannot be built, the game gets the stock prefab, so the piece still works.
/// </summary>
internal static class PieceModel
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    internal const string ModelName = "ModPiece";
    internal const string MoverName = "Mover";
    private const string StockPrefab = "P_WallLight_002_S1_M02";
    private const string MaterialPrefix = ModelName + "_";

    /// <summary>How far the bar over the piece floats above it, in metres.</summary>
    private const float HeadBarAboveTop = 0.15f;

    /// <summary>A poster can be thinner than this, and a click would miss it.</summary>
    private const float ThinnestBox = 0.05f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly Dictionary<string, Texture2D> Pictures = new();

    private static readonly Look[] Looks = Pieces.All.Select(look => new Look(look)).ToArray();

    /// <summary>The pieces the map being loaded uses. Built and cleared at each load.</summary>
    private static readonly HashSet<Look> OnThisMap = new();

    /// <summary>What the stock wall light shines on, for the lights this mod adds.</summary>
    public static int LightMask { get; private set; } = ~0;
    public static int LightLayers { get; private set; } = 1;

    private static Action<string> _log = _ => { };
    private static GameObject? _holder;

    /// <param name="log">For the model's own lines; a hook that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "a piece may look like the stock furniture it is based on";

        _log = log;

        hooks.Patch(typeof(PieceModel), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurModel), consequence: ifMissed);
        hooks.Patch(typeof(PieceModel), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloadingOurModel), consequence: ifMissed);
        hooks.Patch(typeof(PieceModel), typeof(BattleShowWorld), "Initialize", new[] { typeof(GameSaveData), typeof(GameMode) }, prefix: nameof(BuildWhileLoading), consequence: "a piece's model is built when the game first shows it, which can freeze the game for a moment");
    }

    /// <summary>The look whose prefab is at <paramref name="path"/>, or null.</summary>
    private static Look? LookAt(string? path)
    {
        for (var i = 0; i < Looks.Length; i++)
            if (Looks[i].Path == path) return Looks[i];

        return null;
    }

    private static bool GiveOurModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        __result = BuildNow(look) ?? BattleResource.LoadPrefabWithFallback(look.StockPath);

        return false;
    }

    /// <summary>
    /// The game preloads every furniture prefab a level uses from its asset bundles, and ours are in none. The ones the
    /// map uses are built while the loading screen is still up instead.
    /// </summary>
    private static bool SkipPreloadingOurModel(string __1)
    {
        if (LookAt(__1) is not { } look) return true;

        OnThisMap.Add(look);

        return false;
    }

    /// <summary>Runs behind the loading screen, after the preload list is made and before any piece is put up.</summary>
    private static void BuildWhileLoading()
    {
        foreach (var look in OnThisMap) BuildNow(look);

        OnThisMap.Clear();
    }

    /// <summary>
    /// Each model is built the first time the game asks for it, since few homes hold all of them. The ones on the map
    /// were built while it loaded, so this only builds a piece placed for the first time.
    /// </summary>
    private static GameObject? BuildNow(Look look)
    {
        if (look.HasFailed) return null;

        try
        {
            if (Template(look) is { } template) return template;
        }
        catch (Exception ex)
        {
            _log($"the {look.Name}'s model could not be built, so it looks like the stock piece: {ex}");
        }

        look.HasFailed = true;

        return null;
    }

    private static GameObject? Template(Look look)
    {
        if (look.Template != null && !look.Template.WasCollected) return look.Template;

        var stock = BattleResource.LoadPrefabWithFallback(look.StockPath);

        if (stock == null)
        {
            _log($"the prefab {look.StockPath} is missing, so the {look.Name} has no model");

            return null;
        }

        var model = look.Model ??= PieceFile.Read(Resource(look.Piece.ModelFile));

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("NewYearsParty models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(stock, _holder.transform);

        copy.name = look.ResName;
        Build(copy, look, model);
        look.Template = copy;
        look.Model = null;

        return copy;
    }

    private static void Build(GameObject copy, Look look, PieceFile model)
    {
        var root = copy.transform;
        var renderers = copy.GetComponentsInChildren<MeshRenderer>(true);
        var stockMaterial = renderers.Select(renderer => renderer.sharedMaterial).FirstOrDefault(material => material != null);
        var layer = renderers.Length > 0 ? renderers[0].gameObject.layer : copy.layer;

        _log($"building the {look.Name} on {look.StockPath}: {renderers.Length} mesh renderers, layer {layer}, shader {(stockMaterial == null ? "none" : stockMaterial.shader.name)}");

        if (stockMaterial == null) throw new InvalidOperationException("the stock prefab has no material to copy");

        // Only the stock meshes go; everything else on the prefab stays, so the game finds what it looks for.
        foreach (var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(renderer);

        foreach (var renderer in renderers) Object.DestroyImmediate(renderer);

        foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter);

        // The stock lights would shine on whatever the player picked. Our own lights go on later, for the same things.
        var stockLights = copy.GetComponentsInChildren<Light>(true);

        if (stockLights.Length > 0) (LightMask, LightLayers) = (stockLights[0].cullingMask, stockLights[0].renderingLayerMask);

        foreach (var light in stockLights) light.enabled = false;

        var materials = Materials(stockMaterial, look.Piece.Part, look.Piece.Kind.Shine, model);

        var ours = new GameObject(ModelName);
        var scale = root.lossyScale;

        ours.layer = layer;
        ours.transform.SetParent(root, false);
        ours.transform.localRotation = Quaternion.identity;
        ours.transform.localScale = new UnityEngine.Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        var made = new List<MeshRenderer>();

        foreach (var mesh in model.Meshes)
        {
            var name = mesh.Moves ? MoverName : mesh.Kind.ToString();
            var renderer = MakeMesh(ours.transform, name, NewMesh($"{look.Piece.Part}_{name}", mesh), materials[mesh.Kind], layer);

            if (mesh.Moves) renderer.transform.localPosition = Unity(model.Pivot);

            made.Add(renderer);
        }

        // The model files are made for their spots: a floor piece stands on 0, and a ceiling piece hangs from it.
        var (min, max) = model.Bounds();

        var worldMin = ours.transform.TransformPoint(Unity(min));
        var worldMax = ours.transform.TransformPoint(Unity(max));

        foreach (var collider in copy.GetComponentsInChildren<BoxCollider>(true)) (collider.center, collider.size) = Fit(collider.transform, worldMin, worldMax);

        // People walk around a piece on the floor and under everything else.
        foreach (var obstacle in copy.GetComponentsInChildren<NavMeshObstacle>(true))
        {
            if (look.Piece.Kind.Spot == DecorSpot.Floor) (obstacle.center, obstacle.size) = Fit(obstacle.transform, worldMin, worldMax);
            else Object.DestroyImmediate(obstacle);
        }

        if (root.Find("HeadBar") is { } bar && bar != null) bar.position = new UnityEngine.Vector3(bar.position.x, Math.Max(worldMin.y, worldMax.y) + HeadBarAboveTop, bar.position.z);

        if (root.Find("CenterPoint") is { } center && center != null) center.position = (worldMin + worldMax) / 2f;

        var animator = copy.GetComponent<ModelAnimator>();

        if (animator != null)
        {
            var list = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

            foreach (var renderer in made) list.Add(renderer);

            animator.Renderers = list;
            animator.Skinneds = new Il2CppSystem.Collections.Generic.List<SkinnedMeshRenderer>();
        }
        else
        {
            _log($"the stock prefab has no model animator; the {look.Name} may not light up when picked");
        }

        // The game's dyes stay off these pieces. They have their own colors.
        if (copy.GetComponent<FurnitureDyePalette>() is { } palette && palette != null)
        {
            palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(0);
            palette.Targets = new Il2CppReferenceArray<Renderer>(0);
        }

        _log($"{look.Name} model built: {model.TriangleCount} triangles, {made.Count} meshes");
    }

    /// <summary>The middle and size of a box between two world corners, as <paramref name="at"/> measures them.</summary>
    private static (UnityEngine.Vector3 Center, UnityEngine.Vector3 Size) Fit(Transform at, UnityEngine.Vector3 worldMin, UnityEngine.Vector3 worldMax)
    {
        var min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (var i = 0; i < 8; i++)
        {
            var corner = new UnityEngine.Vector3((i & 1) == 0 ? worldMin.x : worldMax.x, (i & 2) == 0 ? worldMin.y : worldMax.y, (i & 4) == 0 ? worldMin.z : worldMax.z);
            var point = at.InverseTransformPoint(corner);

            min = UnityEngine.Vector3.Min(min, point);
            max = UnityEngine.Vector3.Max(max, point);
        }

        return ((min + max) / 2f, UnityEngine.Vector3.Max(max - min, new UnityEngine.Vector3(ThinnestBox, ThinnestBox, ThinnestBox)));
    }

    internal static MeshRenderer MakeMesh(Transform parent, string name, Mesh mesh, Material material, int layer)
    {
        var piece = new GameObject(name) { layer = layer };

        piece.transform.SetParent(parent, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = piece.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = material;

        return renderer;
    }

    internal static Mesh NewMesh(string name, PieceMesh source)
    {
        var mesh = new Mesh { name = name };

        if (source.VertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;

        mesh.vertices = Points(source.Positions);
        mesh.normals = Directions(source.Normals);

        var uvs = new UnityEngine.Vector2[source.VertexCount];

        for (var i = 0; i < uvs.Length; i++) uvs[i] = new UnityEngine.Vector2(source.Uvs[i * 2], source.Uvs[i * 2 + 1]);

        mesh.uv = uvs;
        mesh.triangles = source.Triangles;
        mesh.RecalculateBounds();

        // The game's shader reads these even with a flat normal map.
        mesh.RecalculateTangents();
        mesh.UploadMeshData(true);

        return mesh;
    }

    private static UnityEngine.Vector3[] Points(float[] values)
    {
        var points = new UnityEngine.Vector3[values.Length / 3];

        for (var i = 0; i < points.Length; i++) points[i] = new UnityEngine.Vector3(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]);

        return points;
    }

    /// <summary>Each direction is four signed bytes, and the last is only there to fill the four.</summary>
    private static UnityEngine.Vector3[] Directions(sbyte[] values)
    {
        var directions = new UnityEngine.Vector3[values.Length / 4];

        for (var i = 0; i < directions.Length; i++) directions[i] = new UnityEngine.Vector3(values[i * 4] / 127f, values[i * 4 + 1] / 127f, values[i * 4 + 2] / 127f);

        return directions;
    }

    /// <summary>The piece's materials, copied from the stock one so it is lit like the game's furniture.</summary>
    internal static Dictionary<MeshKind, Material> Materials(Material stock, string part, float shine, PieceFile model)
    {
        var colors = LoadPicture(part + "_Colors", model.Pictures["color"], linear: false);
        var surface = LoadPicture(part + "_Surface", model.Pictures["surface"], linear: true);
        var glow = model.Pictures.TryGetValue("glow", out var bytes) ? LoadPicture(part + "_Glow", bytes, linear: false) : OneColor("Dark", new Color32(0, 0, 0, 255));
        var solid = NewMaterial(stock, part, colors, surface, glow);

        solid.SetVector(EmissionColor, new UnityEngine.Vector4(shine, shine, shine, 1f));

        var clear = new Material(solid) { name = MaterialPrefix + part + "_Clear" };

        MakeClear(clear);

        // The game has no version of the shader that cuts holes, so cut paper is drawn see-through too.
        return new Dictionary<MeshKind, Material> { [MeshKind.Solid] = solid, [MeshKind.Cut] = clear, [MeshKind.Clear] = clear };
    }

    internal static Material NewMaterial(Material stock, string name, Texture colors, Texture surface, Texture glow)
    {
        var material = new Material(stock) { name = MaterialPrefix + name };

        // One picture holds metal in red, gloss in green and shading in blue, as the game's furniture has it.
        foreach (var (map, picture) in new[] { ("_BaseMap", colors), ("_MainTex", colors), ("_MetallicGlossMap", surface), ("_OcclusionMap", surface), ("_BumpMap", OneColor("Flat", new Color32(128, 128, 255, 255))), ("_EmissionMap", glow) })
        {
            if (!material.HasProperty(map)) continue;

            // The stock material may repeat or shift its pictures, and ours fit the model as they are.
            material.SetTexture(map, picture);
            material.SetTextureScale(map, UnityEngine.Vector2.one);
            material.SetTextureOffset(map, UnityEngine.Vector2.zero);
        }

        foreach (var tint in new[] { "_BaseColor", "_Color" })
            if (material.HasProperty(tint)) material.SetColor(tint, Color.white);

        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

        // The game has no version of the shader with a glow alone, so the other maps are turned on with it.
        foreach (var keyword in new[] { "_EMISSION", "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) material.EnableKeyword(keyword);

        return material;
    }

    /// <summary>Sets the game's lit shader to draw see-through, as its material editor would.</summary>
    private static void MakeClear(Material material)
    {
        foreach (var (name, value) in new[] { ("_Surface", 1f), ("_Blend", 0f), ("_ZWrite", 0f), ("_SrcBlend", 1f), ("_DstBlend", 10f) })
            if (material.HasProperty(name)) material.SetFloat(name, value);

        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
    }

    internal static unsafe void Fill(Texture2D texture, byte[] bytes)
    {
        fixed (byte* start = bytes) texture.LoadRawTextureData((IntPtr)start, bytes.Length);

        texture.Apply(false, false);
    }

    internal static Texture2D OneColor(string name, Color32 color)
    {
        if (Pictures.TryGetValue(name, out var known) && !known.WasCollected && known != null) return known;

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = MaterialPrefix + name, hideFlags = HideFlags.HideAndDontSave };

        Fill(texture, new[] { color.r, color.g, color.b, color.a });

        return Pictures[name] = texture;
    }

    internal static Texture2D LoadPicture(string name, byte[] bytes, bool linear)
    {
        // LoadImage gives the texture the picture's size.
        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, true, linear)
        {
            name = MaterialPrefix + name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,

            // Without this the game may clear it away with a level.
            hideFlags = HideFlags.HideAndDontSave,
        };

        if (!ImageConversion.LoadImage(texture, new Il2CppStructArray<byte>(bytes), false)) throw new InvalidOperationException(name + " could not be read");

        // A quarter of the memory. Only a picture whose sides divide by 4 can be packed.
        if (texture.width >= 256 && texture.width % 4 == 0 && texture.height % 4 == 0) texture.Compress(true);

        texture.Apply(false, true);

        return texture;
    }

    private static UnityEngine.Vector3 Unity((float X, float Y, float Z) v) => new(v.X, v.Y, v.Z);

    /// <summary>One piece's model: where the game asks for it, the stock prefab it is built on, and the copy once built.</summary>
    private sealed class Look
    {
        public Look(PieceLook piece)
        {
            Piece = piece;
            Path = Folder + piece.ResName;
        }

        public PieceLook Piece { get; }

        public string Name => Piece.LogName;

        public string ResName => Piece.ResName;

        public string Path { get; }

        public string StockPath => Folder + StockPrefab;

        public GameObject? Template { get; set; }

        public PieceFile? Model { get; set; }

        public bool HasFailed { get; set; }
    }

    internal static byte[] Resource(string name)
    {
        using var stream = typeof(PieceModel).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException("the mod's DLL is missing " + name);
        using var copy = new MemoryStream();

        stream.CopyTo(copy);

        return copy.ToArray();
    }
}
