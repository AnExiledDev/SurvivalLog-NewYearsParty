using System;
using System.Runtime.InteropServices;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.Scripts;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using NewYearsParty.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Numerics = System.Numerics;
using Object = UnityEngine.Object;

namespace NewYearsParty.Adapters;

/// <summary>The see-through materials the effects are drawn with, made from one of the game's fire materials.</summary>
internal static class FireMaterials
{
    private const string Stock = "Assets/RuntimeAssets/Prefabs/FX/LargeFlame01_Molotov.mat";
    private const float SoftEdge = 40f;

    private static Material? _sparks, _spots, _smoke;

    public static Material Sparks => _sparks ??= Make("Sparks", Pictures.Spark(128), 128, addsLight: true);

    public static Material Spots => _spots ??= Make("Spots", Pictures.Spot(64), 64, addsLight: true);

    public static Material Smoke => _smoke ??= Make("Smoke", Pictures.Smoke(128), 128, addsLight: false);

    private static Material Make(string name, byte[] picture, int size, bool addsLight)
    {
        if (!ResourceManager.HasAssetHandle(Stock)) BaseSingleton<BattleResource>.Instance.LoadHandelSync<Material>(Stock);

        var stock = ResourceManager.Load<Material>(Stock);

        if (stock == null) throw new InvalidOperationException("the material " + Stock + " is missing");

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = "NewYear_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };

        PieceModel.Fill(texture, picture);

        // Brightness is stored as a share of the headroom, so the material multiplies it back.
        var bright = addsLight ? FireShape.Headroom : 1f;
        var material = new Material(stock) { name = "NewYear_" + name, hideFlags = HideFlags.HideAndDontSave };

        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", UnityEngine.Vector2.one);
        material.SetTextureOffset("_BaseMap", UnityEngine.Vector2.zero);
        material.SetVector("_BaseColor", new UnityEngine.Vector4(bright, bright, bright, 1f));
        material.SetVector("_EmissionColor", new UnityEngine.Vector4(0f, 0f, 0f, 1f));
        material.SetVector("_SoftParticleFadeParams", new UnityEngine.Vector4(0f, SoftEdge, 0f, 0f));

        if (!addsLight) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        return material;
    }
}

/// <summary>One mesh that is made again every frame from a <see cref="FireShape"/>.</summary>
internal sealed class DrawnShape
{
    private readonly Mesh _mesh;
    private readonly MeshRenderer _renderer;
    private Il2CppStructArray<UnityEngine.Vector3> _places = new(0);
    private Il2CppStructArray<Color32> _colors = new(0);
    private Il2CppStructArray<UnityEngine.Vector2> _spots = new(0);
    private Il2CppStructArray<int> _triangles = new(0);

    public DrawnShape(Transform parent, string name, Material material, int layer, int order)
    {
        _mesh = new Mesh { name = "NewYear_" + name };
        _mesh.MarkDynamic();
        _renderer = PieceModel.MakeMesh(parent, name, _mesh, material, layer);
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        _renderer.sortingOrder = order;
        _renderer.enabled = false;
    }

    public FireShape Shape { get; } = new();

    public bool IsVisible => _renderer.isVisible;

    public void Show()
    {
        var hasAny = Shape.Corners > 0;

        if (_renderer.enabled != hasAny) _renderer.enabled = hasAny;

        if (!hasAny) return;

        if (_places.Length < Shape.Corners)
        {
            _places = new Il2CppStructArray<UnityEngine.Vector3>(Shape.Places.Length);
            _colors = new Il2CppStructArray<Color32>(Shape.Places.Length);
            _spots = new Il2CppStructArray<UnityEngine.Vector2>(Shape.Places.Length);
        }

        if (_triangles.Length < Shape.Indices) _triangles = new Il2CppStructArray<int>(Shape.Triangles.Length);

        MemoryMarshal.Cast<Numerics.Vector3, UnityEngine.Vector3>(Shape.Places.AsSpan(0, Shape.Corners)).CopyTo(_places.AsSpan());
        MemoryMarshal.Cast<uint, Color32>(Shape.Colors.AsSpan(0, Shape.Corners)).CopyTo(_colors.AsSpan());
        MemoryMarshal.Cast<Numerics.Vector2, UnityEngine.Vector2>(Shape.Spots.AsSpan(0, Shape.Corners)).CopyTo(_spots.AsSpan());
        Shape.Triangles.AsSpan(0, Shape.Indices).CopyTo(_triangles.AsSpan());

        const MeshUpdateFlags Quick = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        _mesh.Clear(true);
        _mesh.SetVertices(_places, 0, Shape.Corners, Quick);
        _mesh.SetColors(_colors, 0, Shape.Corners, Quick);
        _mesh.SetUVs(0, _spots, 0, Shape.Corners, Quick);
        _mesh.SetTriangles(_triangles, 0, Shape.Indices, 0, false, 0);

        var (low, high) = (Shape.Low, Shape.High);

        _mesh.bounds = new Bounds(((low + high) / 2f).ToUnity(), (high - low).ToUnity());
    }

    /// <summary>The mesh was made for this one effect, and nothing else would clear it away.</summary>
    public void Free() => Object.Destroy(_mesh);
}

/// <summary>Draws one <see cref="Fire"/> under a transform: its lights, its smoke, and the lamp it throws on the room.</summary>
internal sealed class FireMesh
{
    // The mock-ups measured light another way. This makes a lamp of power 1 about as bright as one of the game's small lamps.
    private const float LampShare = 0.8f;
    private const float MostLamp = 12f;
    private const float DarkLamp = 0.02f;

    private readonly GameObject _root;
    private readonly DrawnShape _smoke, _lights;
    private readonly Light _lamp;

    public FireMesh(Transform? parent, int layer, float lampRange)
    {
        _root = new GameObject("NewYearFire") { layer = layer };

        if (parent != null) _root.transform.SetParent(parent, false);

        _smoke = new DrawnShape(_root.transform, "Smoke", FireMaterials.Smoke, layer, order: 1);
        _lights = new DrawnShape(_root.transform, "Lights", FireMaterials.Sparks, layer, order: 2);
        _lamp = NewLamp(_root.transform, layer, lampRange);
    }

    public Transform Root => _root.transform;

    public static Light NewLamp(Transform parent, int layer, float range)
    {
        var holder = new GameObject("Lamp") { layer = layer };

        holder.transform.SetParent(parent, false);

        var lamp = holder.AddComponent<Light>();

        lamp.type = UnityEngine.LightType.Point;
        lamp.shadows = LightShadows.None;
        lamp.range = range;
        lamp.cullingMask = PieceModel.LightMask;
        lamp.renderingLayerMask = PieceModel.LightLayers;
        lamp.enabled = false;

        return lamp;
    }

    /// <summary>A light's color is stored the way a color picker shows it, and ours are plain brightness.</summary>
    public static void SetLamp(Light lamp, Numerics.Vector3 color, float power)
    {
        var isOn = power > DarkLamp;

        if (lamp.enabled != isOn) lamp.enabled = isOn;

        if (!isOn) return;

        lamp.color = new Color(color.X, color.Y, color.Z).gamma;
        lamp.intensity = power;
    }

    public void Draw(Fire fire, bool isShown)
    {
        _lights.Shape.Clear();
        _smoke.Shape.Clear();

        if (isShown && Viewer.Of(_root.transform) is { } eye)
        {
            _lights.Shape.AddLights(fire, eye);
            _smoke.Shape.AddSmoke(fire, eye);
        }

        _lights.Show();
        _smoke.Show();
        _lamp.transform.localPosition = fire.LampAt.ToUnity();
        SetLamp(_lamp, fire.LampColor, isShown ? MathF.Min(MostLamp, fire.LampPower * LampShare) : 0f);
    }

    public void Free()
    {
        FreeMeshes();

        if (_root != null) Object.Destroy(_root);
    }

    /// <summary>For when the piece took its objects along with it. The meshes would stay in memory.</summary>
    public void FreeMeshes()
    {
        _lights.Free();
        _smoke.Free();
    }
}

/// <summary>The game's camera, as the effects see it.</summary>
internal static class Viewer
{
    /// <summary>The camera, measured from <paramref name="space"/>. Null while there is none.</summary>
    public static Eye? Of(Transform space)
    {
        var camera = Camera.main;

        if (camera == null) return null;

        var view = camera.transform;
        var pixel = 2f * MathF.Tan(camera.fieldOfView * MathF.PI / 360f) / Math.Max(1, camera.pixelHeight);

        return new Eye(space.InverseTransformPoint(view.position).ToCore(), space.InverseTransformDirection(view.right).ToCore(), space.InverseTransformDirection(view.up).ToCore(), pixel);
    }
}

internal static class VectorExtensions
{
    public static UnityEngine.Vector3 ToUnity(this Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    public static Numerics.Vector3 ToCore(this UnityEngine.Vector3 v) => new(v.x, v.y, v.z);
}
