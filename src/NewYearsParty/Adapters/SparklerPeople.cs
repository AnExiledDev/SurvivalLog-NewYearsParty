using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using NewYearsParty.Core;
using UnityEngine;
using Joint = NewYearsParty.Core.Joint;
using Numerics = System.Numerics;
using Object = UnityEngine.Object;
using Vector3 = UnityEngine.Vector3;
using Quaternion = UnityEngine.Quaternion;

namespace NewYearsParty.Adapters;

/// <summary>People who stand near a lit sparkler piece with nothing to do pick up sparklers and wave them about.</summary>
internal static class SparklerPeople
{
    private const float LookEvery = 0.5f;
    private const float SameFloor = 2f;

    private static readonly Dictionary<long, WavingPerson> People = new();
    private static readonly List<long> Done = new();
    private static readonly HashSet<long> CantWave = new();
    private static float _wait;

    public static bool HasAny => People.Count > 0;

    public static void Animate(Dictionary<long, FireworkRig>.ValueCollection burning, float seconds)
    {
        var hasSparklers = Options.PeopleWave && HasSparkler(burning);

        if (hasSparklers)
        {
            _wait -= Time.unscaledDeltaTime;

            if (_wait <= 0f)
            {
                _wait = LookEvery;
                Gather(burning);
            }
        }

        Exception? failure = null;

        foreach (var (id, person) in People)
        {
            if (person.IsGone || person.IsDone)
            {
                Done.Add(id);

                continue;
            }

            try
            {
                person.Step(hasSparklers && IsNear(burning, person.At), seconds);
            }
            catch (Exception ex)
            {
                // The others keep waving, and this one is let go below.
                failure ??= ex;
                Done.Add(id);
                CantWave.Add(id);

                continue;
            }

            if (person.IsDone) Done.Add(id);
        }

        foreach (var id in Done) Drop(id);

        Done.Clear();

        if (failure != null) ExceptionDispatchInfo.Throw(failure);
    }

    public static void Forget(long agent)
    {
        if (People.Count > 0) Drop(agent);

        // The id can belong to someone else in another save.
        CantWave.Remove(agent);
    }

    private static void Drop(long id)
    {
        if (People.Remove(id, out var person)) person.Free();
    }

    private static void Gather(Dictionary<long, FireworkRig>.ValueCollection burning)
    {
        if (GameSingleton.Existing<BattleLogicWorld>()?._AgentManager is not { } agents) return;

        if (agents.GetLeadingRole() is { } player) Add(player, burning);

        var others = agents.GetDynamicNpcs();

        for (var i = 0; i < (others?.Count ?? 0); i++) Add(others![i], burning);
    }

    private static void Add(BaseAgent agent, Dictionary<long, FireworkRig>.ValueCollection burning)
    {
        var id = agent.InstanceId;

        if (agent.IsDead || People.ContainsKey(id) || CantWave.Contains(id)) return;
        if (PartyRigs.ModelOf(id) is not { } model || model.Obj == null || !IsNear(burning, model.Obj.transform.position) || !WavingPerson.IsFree(model)) return;

        // Robots and pets have no human bones.
        if (Bones.Of(model) is not { } bones)
        {
            CantWave.Add(id);

            return;
        }

        if (Poser.IsStanding(bones)) People[id] = new WavingPerson(model, bones, (int)(id & 0xffff));
    }

    // These run every frame. The collection is passed as its own type so foreach makes no garbage.
    private static bool HasSparkler(Dictionary<long, FireworkRig>.ValueCollection burning)
    {
        foreach (var fire in burning)
            if (fire is { IsSparkler: true, IsBurning: true }) return true;

        return false;
    }

    private static bool IsNear(Dictionary<long, FireworkRig>.ValueCollection burning, Vector3 at)
    {
        foreach (var fire in burning)
        {
            if (fire is not { IsSparkler: true, IsBurning: true }) continue;

            var way = fire.At - at;

            if (Mathf.Abs(way.y) < SameFloor && way.x * way.x + way.z * way.z <= Options.WaveMeters * Options.WaveMeters) return true;
        }

        return false;
    }
}

/// <summary>One person with a sparkler in one hand, or one in each.</summary>
internal sealed class WavingPerson
{
    private const float StartSeconds = 0.9f;
    private const float StopSeconds = 0.6f;
    private const float StandingSpeed = 0.15f;
    private const float LampRange = 5f;

    private static readonly Numerics.Vector3 Warm = Fire.Rgb("ffc46b");
    private static bool _hasStates = true;

    private readonly AgentModel _model;
    private readonly Bones _bones;
    private readonly int _person;
    private readonly Fire _fire;
    private readonly FireMesh _mesh;
    private readonly (HandSparkler Sparkler, Transform Stick, bool IsRight)[] _hands;
    private readonly Renderer? _renderer;
    private float _strength, _seconds;
    private Vector3 _was;

    public WavingPerson(AgentModel model, Bones bones, int person)
    {
        _model = model;
        _bones = bones;
        _person = person;
        _fire = new Fire(1400, person + 1, glows: 1400) { HasFloor = true };

        // The sparks stay in the air where they were made, so they don't hang from the person.
        _mesh = new FireMesh(null, model.Obj.layer, LampRange);
        _mesh.Root.position = _was = At;
        _hands = (HasTwo ? new[] { true, false } : new[] { true }).Select(isRight => (new HandSparkler(isRight ? "r" : "l"), SparklerStick.New(_mesh.Root, model.Obj.layer), isRight)).ToArray();
        _renderer = model.Obj.GetComponentInChildren<SkinnedMeshRenderer>();
    }

    public bool IsGone => _model.Obj == null || _model.Obj.WasCollected || _bones.IsGone;

    public bool IsDone { get; private set; }

    public Vector3 At => _model.Obj.transform.position;

    private bool HasTwo => _person % 3 == 1;

    /// <summary>Whether the game has them stand about with nothing to do and nothing in their hand.</summary>
    public static bool IsFree(AgentModel model)
    {
        if (!_hasStates) return true;

        try
        {
            // The game clears this bone when they put the thing away.
            if (model._propHandBone != null) return false;

            return model._stateDictionary_k__BackingField is { } states && states.TryGetValue(AniState.Idle, out var isIdle) && isIdle;
        }
        catch (Exception)
        {
            // Then standing still has to be enough.
            _hasStates = false;

            return true;
        }
    }

    public void Step(bool isWanted, float seconds)
    {
        _bones.GiveBack();

        if (_model.isTimePaused) seconds = 0f;

        if (seconds > 0f)
        {
            var speed = (At - _was).magnitude / seconds;
            var wants = isWanted && speed < StandingSpeed && IsFree(_model) && Poser.IsStanding(_bones);

            _was = At;
            _strength = Mathf.Clamp01(_strength + (wants ? seconds / StartSeconds : -seconds / StopSeconds));
            _seconds += seconds;
        }

        var hot = Fire.Ease(_strength, 0.55f, 1f);

        if (_strength > 0f) Pose();

        var isShown = _renderer == null || (_renderer.enabled && _renderer.gameObject.activeInHierarchy);
        var middle = Numerics.Vector3.Zero;
        var trail = WaveMoves.At(_seconds, _person, HasTwo).Trail;

        // It burns down over the time the piece does, and a new one is lit when it is out.
        var left = 1f - _seconds / Math.Max(10f, Options.SparklerSeconds) % 1f;

        _fire.Share = Options.SparkShare;
        _fire.Step(seconds);

        foreach (var (sparkler, stick, isRight) in _hands)
        {
            var (grip, way) = Poser.Stick(_bones, isRight);
            var local = grip - _mesh.Root.position.ToCore();

            stick.gameObject.SetActive(isShown && _strength > 0.3f);
            stick.localPosition = local.ToUnity();
            stick.localRotation = Quaternion.FromToRotation(Vector3.up, way.ToUnity());
            middle += sparkler.Step(_fire, local, way, left, hot, trail, seconds) / _hands.Length;
        }

        if (hot > 0f && seconds > 0f)
        {
            _fire.Shine(Warm, hot * _fire.Any(1.5f, 1.9f), middle);
            FireSound.Hiss(0.2f * hot, At);
        }

        _mesh.Draw(_fire, isShown);

        if (_strength <= 0f && _fire.IsOver) IsDone = true;
    }

    public void Free()
    {
        if (!IsGone) _bones.GiveBack();

        _mesh.Free();
    }

    private void Pose()
    {
        var ahead = _model.Obj.transform.forward;

        ahead.y = 0f;
        ahead.Normalize();
        _bones.Remember();
        Poser.Apply(_bones, WaveMoves.At(_seconds, _person, HasTwo), Vector3.Cross(Vector3.up, ahead).ToCore(), ahead.ToCore());
        _bones.Fold(true, 1f);
        _bones.Fold(false, HasTwo ? 1f : 0.55f);
        _bones.Blend(Mathf.SmoothStep(0f, 1f, _strength));
    }
}

/// <summary>The bones of one of the game's people.</summary>
internal sealed class Bones : IBody
{
    private static readonly HumanBodyBones[] Named =
    {
        HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
        HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal,
        HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftLittleProximal,
        HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
        HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
    };

    private static readonly float[] Curls = { 1.15f, 1.45f, 0.9f };
    private static readonly float[] ThumbCurls = { 0.6f, 0.15f, 0.15f };

    private readonly Transform[] _joints;
    private readonly (Transform Bone, float Angle, bool IsRight)[] _fingers;

    // Every bone that gets turned, with what the game had and what we made of it.
    private readonly Transform[] _all;
    private readonly Quaternion[] _saved, _written;
    private Vector3 _savedHips, _writtenHips;
    private bool _hasWritten;

    private Bones(Transform[] joints, (Transform, float, bool)[] fingers)
    {
        _joints = joints;
        _fingers = fingers;

        // The first joints of the fingers are in both lists.
        _all = joints.Concat(fingers.Select(finger => finger.Item1)).GroupBy(bone => bone.Pointer).Select(same => same.First()).ToArray();
        _saved = new Quaternion[_all.Length];
        _written = new Quaternion[_all.Length];
    }

    public bool IsGone => _joints[0] == null || _joints[0].WasCollected;

    /// <summary>Null when the model has no human skeleton, or one without fingers.</summary>
    public static Bones? Of(AgentModel model)
    {
        var animator = model._Animator_k__BackingField?.AnimatorPlayer;

        if (animator == null || !animator.isHuman) return null;

        var joints = Named.Select(name => animator.GetBoneTransform(name)).ToArray();

        // A chest is optional in a human skeleton. The spine then bends twice.
        if (joints[(int)Joint.Chest] == null) joints[(int)Joint.Chest] = joints[(int)Joint.Spine];
        if (joints[(int)Joint.Neck] == null) joints[(int)Joint.Neck] = joints[(int)Joint.Head];
        if (joints.Any(joint => joint == null)) return null;

        var fingers = new List<(Transform, float, bool)>();

        foreach (var isRight in new[] { true, false })
        foreach (var finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
        {
            var parts = new[] { "Proximal", "Intermediate", "Distal" };

            for (var i = 0; i < parts.Length; i++)
            {
                var bone = animator.GetBoneTransform(Enum.Parse<HumanBodyBones>((isRight ? "Right" : "Left") + finger + parts[i]));

                if (bone != null) fingers.Add((bone, (finger == "Thumb" ? ThumbCurls : Curls)[i], isRight));
            }
        }

        return new Bones(joints, fingers.ToArray());
    }

    public Numerics.Vector3 At(Joint joint) => _joints[(int)joint].position.ToCore();

    public Numerics.Quaternion Facing(Joint joint)
    {
        var facing = _joints[(int)joint].rotation;

        return new Numerics.Quaternion(facing.x, facing.y, facing.z, facing.w);
    }

    public void Face(Joint joint, Numerics.Quaternion facing) => _joints[(int)joint].rotation = new Quaternion(facing.X, facing.Y, facing.Z, facing.W);

    public void MoveHips(Numerics.Vector3 at) => _joints[0].position = at.ToUnity();

    /// <summary>Closes a hand round the stick. A <paramref name="share"/> under 1 leaves it half open.</summary>
    public void Fold(bool isRight, float share)
    {
        var axis = Poser.FoldAxis(this, isRight).ToUnity();

        foreach (var (bone, angle, isRightOne) in _fingers)
            if (isRightOne == isRight) bone.rotation = Quaternion.AngleAxis(angle * share * Mathf.Rad2Deg, axis) * bone.rotation;
    }

    public void Remember()
    {
        for (var i = 0; i < _all.Length; i++) _saved[i] = _all[i].localRotation;

        _savedHips = _joints[0].localPosition;
    }

    /// <summary>Goes only part of the way from where the game had them to the pose they are in now.</summary>
    public void Blend(float part)
    {
        for (var i = 0; i < _all.Length; i++)
        {
            _all[i].localRotation = Quaternion.Slerp(_saved[i], _all[i].localRotation, part);
            _written[i] = _all[i].localRotation;
        }

        _joints[0].localPosition = Vector3.Lerp(_savedHips, _joints[0].localPosition, part);
        _writtenHips = _joints[0].localPosition;
        _hasWritten = true;
    }

    /// <summary>
    /// Puts back every bone the game has not moved since. It moves them all while its animation runs, but not while it
    /// is paused or off, and then our own pose would be bent again on top of itself.
    /// </summary>
    public void GiveBack()
    {
        if (!_hasWritten) return;

        _hasWritten = false;

        for (var i = 0; i < _all.Length; i++)
            if (IsSame(_all[i].localRotation, _written[i])) _all[i].localRotation = _saved[i];

        if ((_joints[0].localPosition - _writtenHips).sqrMagnitude < 1e-10f) _joints[0].localPosition = _savedHips;
    }

    private static bool IsSame(Quaternion a, Quaternion b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) + Mathf.Abs(a.z - b.z) + Mathf.Abs(a.w - b.w) < 1e-5f;
}

/// <summary>The thin grey stick of a sparkler. It takes the material of the sparkler pieces, which are made of the same wire.</summary>
internal static class SparklerStick
{
    private const float Thick = 0.0022f;

    private static Mesh? _mesh;
    private static Material? _material;

    /// <summary>The material of a sparkler piece that was lit. People only wave near one.</summary>
    public static Material? Stock { get; set; }

    public static Transform New(Transform parent, int layer)
    {
        _mesh ??= NewMesh();
        _material ??= NewMaterial();

        return PieceModel.MakeMesh(parent, "Stick", _mesh, _material, layer).transform;
    }

    private static Material NewMaterial()
    {
        if (Stock == null) throw new InvalidOperationException("no sparkler piece has been lit yet");

        return PieceModel.NewMaterial(Stock, "Stick", PieceModel.OneColor("StickColor", new Color32(120, 118, 116, 255)), PieceModel.OneColor("StickSurface", new Color32(60, 90, 255, 255)), PieceModel.OneColor("StickGlow", new Color32(0, 0, 0, 255)));
    }

    /// <summary>A square rod from just under the hand to the tip of a new sparkler.</summary>
    private static Mesh NewMesh()
    {
        var places = new Vector3[16];
        var facings = new Vector3[16];
        var triangles = new int[24];

        for (var side = 0; side < 4; side++)
        {
            var outward = Quaternion.AngleAxis(side * 90f, Vector3.up) * Vector3.forward;
            var along = Vector3.Cross(Vector3.up, outward);

            for (var corner = 0; corner < 4; corner++)
            {
                places[side * 4 + corner] = (outward + along * (corner % 2 == 0 ? -1f : 1f)) * Thick / 2f + Vector3.up * (corner < 2 ? -0.03f : HandSparkler.Length);
                facings[side * 4 + corner] = outward;
            }

            var first = side * 4;

            new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 }.CopyTo(triangles, side * 6);
        }

        var mesh = new Mesh { name = "NewYear_Stick", hideFlags = HideFlags.HideAndDontSave };

        mesh.vertices = places;
        mesh.normals = facings;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        return mesh;
    }
}
