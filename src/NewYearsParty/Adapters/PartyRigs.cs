using System;
using System.Collections.Generic;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using NewYearsParty.Core;
using UnityEngine;

namespace NewYearsParty.Adapters;

/// <summary>
/// Everything of this mod that moves: the fireworks that burn now, the mirror balls, and the people with sparklers.
/// All of it is stepped here once a frame, and with nothing burning and no mirror ball there is nothing to do.
/// </summary>
internal static class PartyRigs
{
    // After a long hitch the show goes on from where it was instead of jumping ahead.
    private const float LongestStep = 0.05f;

    private static readonly Dictionary<IntPtr, BallRig> Balls = new();
    private static readonly Dictionary<long, FireworkRig> Burning = new();
    private static readonly List<IntPtr> GoneBalls = new();
    private static readonly List<long> GoneFires = new();
    private static readonly HashSet<string> Reported = new();

    private static Action<string> _log = _ => { };

    public static int BallCount => Balls.Count;

    public static int BurningCount => Burning.Count;

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _log = log;
        FireSound.Log = log;

        // This is the last thing the game sets up on every piece of furniture, whether it is new, moved or loaded.
        hooks.Patch(typeof(PartyRigs), typeof(AgentModel), "InitFridgeDoor", postfix: nameof(AfterSetup), consequence: "mirror balls hang still and throw no light");
        hooks.Patch(typeof(PartyRigs), typeof(AgentModel), "OnDestroy", prefix: nameof(BeforeDestroy), consequence: "a mirror ball's light may stay behind after it is packed");
    }

    /// <summary>Lights a placed firework. One that still burns goes on as it was.</summary>
    public static void Light(long furniture)
    {
        if (Burning.ContainsKey(furniture)) return;

        var model = ModelOf(furniture);

        if (model?.Obj == null || Pieces.Of(model.configId) is not { } look || !Pieces.IsFirework(look.Kind)) return;

        var body = model.Obj.transform.Find(PieceModel.ModelName);

        if (body != null) Burning[furniture] = new FireworkRig(model, body, look, Environment.TickCount ^ (int)furniture);
    }

    /// <summary>
    /// Once a frame, after the game has moved everyone. One piece that fails is dropped, and the others go on. Plain
    /// try and catch here, since a lambda would make garbage every frame.
    /// </summary>
    public static void Animate()
    {
        var step = Mathf.Min(Time.deltaTime, LongestStep);

        foreach (var (key, ball) in Balls)
        {
            if (ball.IsGone)
            {
                GoneBalls.Add(key);

                continue;
            }

            try
            {
                ball.Step(step);
            }
            catch (Exception ex)
            {
                Report(ex);
                GoneBalls.Add(key);
            }
        }

        foreach (var key in GoneBalls)
        {
            Balls[key].Free();
            Balls.Remove(key);
        }

        GoneBalls.Clear();

        foreach (var (key, fire) in Burning)
        {
            if (fire.IsOver)
            {
                GoneFires.Add(key);

                continue;
            }

            try
            {
                fire.Step(step);
            }
            catch (Exception ex)
            {
                Report(ex);
                GoneFires.Add(key);
            }
        }

        foreach (var key in GoneFires)
        {
            Burning[key].Free();
            Burning.Remove(key);
        }

        GoneFires.Clear();

        try
        {
            SparklerPeople.Animate(Burning.Values, step);
        }
        catch (Exception ex)
        {
            Report(ex);
        }

        FireSound.Update(Burning.Count > 0 || SparklerPeople.HasAny, Time.unscaledDeltaTime);
    }

    internal static AgentModel? ModelOf(long agent) => GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager?.GetAgentModelByLogicInstanceId(agent);

    /// <summary>Runs for every piece of furniture the game sets up, so it makes no garbage.</summary>
    private static void AfterSetup(AgentModel __instance)
    {
        try
        {
            if (Pieces.Of(__instance.configId) is not { Kind.Key: "disco" } look || __instance.Obj == null) return;

            var body = __instance.Obj.transform.Find(PieceModel.ModelName);
            var mover = body == null ? null : body.Find(PieceModel.MoverName);

            // Without its own model the piece looks like the stock one, and there is no ball to turn.
            if (mover == null) return;

            Remove(__instance.Obj.Pointer);
            Balls[__instance.Obj.Pointer] = new BallRig(mover, look.Style);
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    /// <summary>Runs for every model the game takes down, so it makes no garbage.</summary>
    private static void BeforeDestroy(AgentModel __instance)
    {
        try
        {
            if (Burning.Count > 0 && Burning.Remove(__instance.logicInstanceId, out var fire)) fire.Free();
            if (Balls.Count > 0 && __instance.Obj != null) Remove(__instance.Obj.Pointer);

            SparklerPeople.Forget(__instance.logicInstanceId);
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    private static void Remove(IntPtr body)
    {
        if (Balls.Remove(body, out var ball)) ball.Free();
    }

    private static void Report(Exception ex)
    {
        if (Reported.Add(ex.GetType().FullName + ex.Message)) _log("a party effect stopped: " + ex);
    }
}

/// <summary>One lit fountain, rocket box or sparkler piece.</summary>
internal sealed class FireworkRig
{
    private const float LampRange = 11f;
    private const float SparklerRange = 6f;

    private readonly AgentModel _model;
    private readonly Transform _body;
    private readonly Renderer? _renderer;
    private readonly Firework _show;
    private readonly FireMesh _mesh;

    public FireworkRig(AgentModel model, Transform body, PieceLook look, int seed)
    {
        _model = model;
        _body = body;
        _renderer = body.GetComponentInChildren<MeshRenderer>();
        _show = look.Kind.Key switch
        {
            "fountain" => new Fountain(look.Style, Options.FountainSeconds, seed),
            "rockets" => new Rockets(look.Style, seed),
            _ => new Sparklers(look.Style, Options.SparklerSeconds, seed),
        };
        IsSparkler = _show is Sparklers;

        if (IsSparkler && _renderer != null) SparklerStick.Stock = _renderer.sharedMaterial;

        // Sparks bounce off the floor, and a sparkler piece stands on a table.
        _show.Fire.HasFloor = !IsSparkler;
        _show.Heard = (bang, at, loud) => FireSound.Bang(bang, loud, _body.TransformPoint(at.ToUnity()));
        _mesh = new FireMesh(body, body.gameObject.layer, IsSparkler ? SparklerRange : LampRange);
    }

    public bool IsSparkler { get; }

    public bool IsOver => _show.IsOver || !IsHere;

    /// <summary>Whether people near it still hold burning sparklers. They stop a little before the piece does.</summary>
    public bool IsBurning => IsHere && _show.Fire.Now < _show.Length - 1f;

    public Vector3 At => _body.position;

    private bool IsHere => _body != null && !_body.WasCollected;

    public void Step(float seconds)
    {
        if (_model.isTimePaused) seconds = 0f;

        _show.Fire.Share = Options.SparkShare;

        // The number the rockets draw in the sky has to read the right way for the viewer.
        if (Viewer.Of(_mesh.Root) is { } eye) _show.Fire.Facing = MathF.Atan2(-eye.Right.Z, eye.Right.X);

        _show.Step(seconds);

        if (seconds > 0f) FireSound.Hiss(_show.Hiss, _body.position);

        _mesh.Draw(_show.Fire, _renderer == null || (_renderer.enabled && _renderer.gameObject.activeInHierarchy));
    }

    public void Free()
    {
        if (IsHere) _mesh.Free();
        else _mesh.FreeMeshes();
    }
}

/// <summary>A mirror ball that turns and throws spots of light on the walls and the floor.</summary>
internal sealed class BallRig
{
    private const float Radius = 0.312f;
    private const float Turn = -0.22f;
    private const float Beat = 1f / 30f;
    private const float SpotPower = 1.1f;
    private const float BeamPower = 0.07f;
    private const float LampPower = 1.3f;
    private const float LampRange = 7f;

    // The layers that hold the walls and the floors. Furniture's boxes are bigger than it looks, so spots would float on them.
    private const int RoomMask = (1 << 6) | (1 << 7) | (1 << 9);

    private readonly Transform _ball;
    private readonly Renderer? _renderer;
    private readonly BallLight _light;
    private GameObject? _root;
    private DrawnShape? _spots, _beams;
    private Light? _lamp;
    private float _seconds, _wait;

    public BallRig(Transform ball, int style)
    {
        _ball = ball;
        _renderer = ball.GetComponentInChildren<MeshRenderer>();
        _light = new BallLight(style);
    }

    public bool IsGone => _ball == null || _ball.WasCollected;

    public void Step(float seconds)
    {
        _seconds += seconds;
        _wait -= Time.unscaledDeltaTime;

        if (_wait > 0f) return;

        _wait = Beat;
        _ball.localRotation = Quaternion.AngleAxis(_seconds * Turn * Mathf.Rad2Deg, UnityEngine.Vector3.up);

        // A home shows one floor at a time, and hides the others by turning their pieces off.
        var isShown = Options.BallLight > 0f && (_renderer == null || (_renderer.enabled && _renderer.gameObject.activeInHierarchy));

        if (!isShown && _root == null) return;

        if (_root == null) Build();
        if (_root!.activeSelf != isShown) _root.SetActive(isShown);
        if (!isShown) return;

        _root.transform.SetPositionAndRotation(_ball.position, Quaternion.identity);
        FireMesh.SetLamp(_lamp!, _light.Glow(_seconds), LampPower * Options.BallLight);

        // Out of sight there is nothing to aim the spots at. The first drawing has not been seen yet.
        var wasDrawn = _spots!.Shape.Corners > 0;

        if (wasDrawn && _renderer != null && !_renderer.isVisible && !_spots.IsVisible && !_beams!.IsVisible) return;
        if (Viewer.Of(_root.transform) is not { } eye) return;

        var ball = _ball.position.ToCore();

        _spots.Shape.Clear();
        _light.AddSpots(_spots.Shape, Find, ball, eye.At + ball, _seconds, SpotPower * Options.BallLight);
        _spots.Show();
        _beams!.Shape.Clear();
        _light.AddBeams(_beams.Shape, eye, Radius, _seconds, BeamPower * Options.BallLight);
        _beams.Show();
    }

    public void Free()
    {
        _spots?.Free();
        _beams?.Free();

        if (_root != null) UnityEngine.Object.Destroy(_root);

        _root = null;
    }

    // It stands on its own in the scene, since a piece may be turned and the spots are laid out in the room.
    private void Build()
    {
        var layer = _ball.gameObject.layer;

        _root = new GameObject("NewYearMirrorBall") { layer = layer };
        _spots = new DrawnShape(_root.transform, "Spots", FireMaterials.Spots, layer, order: 0);
        _beams = new DrawnShape(_root.transform, "Beams", FireMaterials.Sparks, layer, order: 2);
        _lamp = FireMesh.NewLamp(_root.transform, layer, LampRange);
    }

    private static bool Find(System.Numerics.Vector3 from, System.Numerics.Vector3 way, float reach, out System.Numerics.Vector3 at, out System.Numerics.Vector3 facing)
    {
        var isHit = Physics.Raycast(from.ToUnity(), way.ToUnity(), out var hit, reach, RoomMask, QueryTriggerInteraction.Ignore);

        at = isHit ? hit.m_Point.ToCore() : default;
        facing = isHit ? hit.m_Normal.ToCore() : default;

        return isHit;
    }
}
