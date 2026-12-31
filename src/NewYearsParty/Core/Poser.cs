using System;
using System.Collections.Generic;
using System.Numerics;

namespace NewYearsParty.Core;

public enum Joint
{
    Hips, Spine, Chest, Neck, Head,
    RightArm, RightElbow, RightHand, RightMiddle, RightIndex, RightLittle,
    LeftArm, LeftElbow, LeftHand, LeftMiddle, LeftIndex, LeftLittle,
    RightLeg, RightKnee, RightFoot,
    LeftLeg, LeftKnee, LeftFoot,
}

/// <summary>The bones of one person, in the world. Turning or moving one takes everything that hangs from it along.</summary>
public interface IBody
{
    Vector3 At(Joint joint);

    Quaternion Facing(Joint joint);

    void Face(Joint joint, Quaternion facing);

    void MoveHips(Vector3 at);
}

/// <summary>
/// Puts a person into a <see cref="WavePose"/>, starting from however the game has them stand. It only uses where the
/// joints are, never how a bone's own axes lie, so it works on every character whatever its bones are called.
/// </summary>
public static class Poser
{
    private const float LongestReach = 0.985f;

    /// <summary>Whether the person stands on their feet. Sitting, sleeping and crouching people are left alone.</summary>
    public static bool IsStanding(IBody body)
    {
        var hips = body.At(Joint.Hips);
        var spine = body.At(Joint.Head) - hips;

        return spine.Y > 0.9f * spine.Length() && IsStraight(body, Joint.RightLeg, Joint.RightKnee, Joint.RightFoot) && IsStraight(body, Joint.LeftLeg, Joint.LeftKnee, Joint.LeftFoot);
    }

    /// <param name="right">Which way the person's right is, one meter long and level.</param>
    /// <param name="ahead">Which way they face, the same.</param>
    public static void Apply(IBody body, in WavePose pose, Vector3 right, Vector3 ahead)
    {
        var beat = MathF.Sin(pose.Beat * MathF.Tau);
        var air = MathF.Max(0f, beat);
        var land = MathF.Max(0f, -beat);

        if (pose.Spin != 0f)
        {
            var spin = Quaternion.CreateFromAxisAngle(Vector3.UnitY, pose.Spin);

            body.Face(Joint.Hips, spin * body.Facing(Joint.Hips));
            right = Vector3.Transform(right, spin);
            ahead = Vector3.Transform(ahead, spin);
        }

        var rightFoot = Foot(body, Joint.RightFoot);
        var leftFoot = Foot(body, Joint.LeftFoot);
        var jump = pose.Hop * air;

        body.MoveHips(body.At(Joint.Hips) + new Vector3(0f, jump - 0.012f - (pose.Hop * 0.55f + 0.012f) * land, 0f));

        var bend = pose.Lean + land * pose.Hop * 0.7f;

        Tilt(body, Joint.Hips, pose.Lean * 0.4f + land * pose.Hop * 0.8f, pose.Yaw * 0.3f, pose.Roll * 0.35f, right, ahead);
        Tilt(body, Joint.Spine, bend, pose.Yaw * 0.6f, pose.Roll * 0.55f, right, ahead);
        Tilt(body, Joint.Chest, bend * 0.8f, pose.Yaw * 0.8f, pose.Roll * 0.6f, right, ahead);
        Tilt(body, Joint.Neck, -pose.Up * 0.42f, -pose.Yaw * 0.7f, -pose.Roll * 0.5f, right, ahead);
        Tilt(body, Joint.Head, -pose.Up * 0.5f + 0.05f * MathF.Sin(pose.Beat * 5f), 0f, 0f, right, ahead);

        Step(body, Joint.RightLeg, Joint.RightKnee, Joint.RightFoot, rightFoot, jump, air * pose.Hop, right, right, ahead);
        Step(body, Joint.LeftLeg, Joint.LeftKnee, Joint.LeftFoot, leftFoot, jump, air * pose.Hop, -right, right, ahead);

        Reach(body, Joint.RightArm, Joint.RightElbow, Joint.RightHand, Joint.RightMiddle, Joint.RightIndex, Joint.RightLittle, pose.Right, right, ahead);
        Reach(body, Joint.LeftArm, Joint.LeftElbow, Joint.LeftHand, Joint.LeftMiddle, Joint.LeftIndex, Joint.LeftLittle, pose.Left, -right, ahead);

        if (pose.Steady > 0f) HoldStill(body, pose.Steady, right, ahead);
    }

    /// <summary>Where the sparkler sits in a hand and which way it points.</summary>
    public static (Vector3 Grip, Vector3 Way) Stick(IBody body, bool isRight)
    {
        var (hand, middle, index, little) = isRight ? (Joint.RightHand, Joint.RightMiddle, Joint.RightIndex, Joint.RightLittle) : (Joint.LeftHand, Joint.LeftMiddle, Joint.LeftIndex, Joint.LeftLittle);
        var (fingers, thumbSide) = Palm(body, hand, middle, index, little);
        var palm = Vector3.Cross(fingers, thumbSide) * (isRight ? 1f : -1f);
        var length = Vector3.Distance(body.At(hand), body.At(middle));

        return (body.At(hand) + fingers * length * 0.85f + palm * 0.034f + thumbSide * 0.012f, StickWay(fingers, thumbSide));
    }

    /// <summary>The axis the fingers of a hand fold round to make a fist, for a positive angle.</summary>
    public static Vector3 FoldAxis(IBody body, bool isRight)
    {
        var (fingers, thumbSide) = isRight ? Palm(body, Joint.RightHand, Joint.RightMiddle, Joint.RightIndex, Joint.RightLittle) : Palm(body, Joint.LeftHand, Joint.LeftMiddle, Joint.LeftIndex, Joint.LeftLittle);
        var palm = Vector3.Cross(fingers, thumbSide) * (isRight ? 1f : -1f);

        return Vector3.Cross(fingers, palm);
    }

    private static Vector3 StickWay(Vector3 fingers, Vector3 thumbSide) => Vector3.Normalize(fingers * 0.6f + thumbSide * 0.8f);

    private static bool IsStraight(IBody body, Joint top, Joint middle, Joint end)
    {
        var (from, bend, to) = (body.At(top), body.At(middle), body.At(end));

        return from.Y - to.Y > 0.9f * (Vector3.Distance(from, bend) + Vector3.Distance(bend, to));
    }

    private static (Vector3 At, Quaternion Facing) Foot(IBody body, Joint foot) => (body.At(foot), body.Facing(foot));

    private static void Tilt(IBody body, Joint joint, float lean, float yaw, float roll, Vector3 right, Vector3 ahead)
    {
        // A positive angle round the right hand side bends forward, and one round the front tips to the left.
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -yaw) * Quaternion.CreateFromAxisAngle(right, lean) * Quaternion.CreateFromAxisAngle(ahead, roll);

        body.Face(joint, Quaternion.Normalize(turn * body.Facing(joint)));
    }

    private static void Step(IBody body, Joint leg, Joint knee, Joint foot, (Vector3 At, Quaternion Facing) was, float jump, float air, Vector3 outward, Vector3 right, Vector3 ahead)
    {
        Bend(body, leg, knee, foot, was.At + new Vector3(0f, jump * 1.04f, 0f) - ahead * air * 0.7f, ahead + outward * 0.22f);
        body.Face(foot, Quaternion.Normalize(Quaternion.CreateFromAxisAngle(right, air * 3.6f) * was.Facing));
    }

    private static void Reach(IBody body, Joint arm, Joint elbow, Joint hand, Joint middle, Joint index, Joint little, Vector3 goal, Vector3 outward, Vector3 ahead)
    {
        var shoulder = body.At(arm);
        var length = Vector3.Distance(shoulder, body.At(elbow)) + Vector3.Distance(body.At(elbow), body.At(hand));

        Bend(body, arm, elbow, hand, shoulder + (outward * goal.X + Vector3.UnitY * goal.Y + ahead * goal.Z) * length, outward * 0.75f - Vector3.UnitY * 0.6f - ahead * 0.35f);

        // Straighten the wrist, then roll the forearm and the hand until the thumb side points up and in.
        var along = Vector3.Normalize(body.At(hand) - body.At(elbow));

        Turn(body, hand, Between(Palm(body, hand, middle, index, little).Fingers, along));

        var now = Flat(Palm(body, hand, middle, index, little).ThumbSide, along);
        var want = Flat(-outward * 0.55f + Vector3.UnitY * 0.62f + ahead * 0.6f, along);
        var roll = MathF.Atan2(Vector3.Dot(Vector3.Cross(now, want), along), Vector3.Dot(now, want));

        Turn(body, elbow, Quaternion.CreateFromAxisAngle(along, roll * 0.5f));
        Turn(body, hand, Quaternion.CreateFromAxisAngle(along, roll * 0.5f));
    }

    private static void HoldStill(IBody body, float steady, Vector3 right, Vector3 ahead)
    {
        var (fingers, thumbSide) = Palm(body, Joint.RightHand, Joint.RightMiddle, Joint.RightIndex, Joint.RightLittle);
        var still = Between(StickWay(fingers, thumbSide), Vector3.Normalize(right * 0.1f + Vector3.UnitY * 0.6f + ahead * 0.8f));

        Turn(body, Joint.RightHand, Quaternion.Slerp(Quaternion.Identity, still, steady));
    }

    /// <summary>Bends an arm or a leg so its end is at <paramref name="goal"/>, or as near as it reaches, with the joint in the middle toward <paramref name="toward"/>.</summary>
    private static void Bend(IBody body, Joint top, Joint middle, Joint end, Vector3 goal, Vector3 toward)
    {
        var from = body.At(top);
        var upper = Vector3.Distance(from, body.At(middle));
        var lower = Vector3.Distance(body.At(middle), body.At(end));
        var way = goal - from;
        var far = Math.Clamp(way.Length(), MathF.Abs(upper - lower) + 0.05f, (upper + lower) * LongestReach);

        way = Vector3.Normalize(way);

        var along = (upper * upper - lower * lower + far * far) / (2f * far);
        var elbow = from + way * along + Flat(toward, way) * MathF.Sqrt(MathF.Max(1e-6f, upper * upper - along * along));

        Turn(body, top, Between(Vector3.Normalize(body.At(middle) - from), Vector3.Normalize(elbow - from)));
        Turn(body, middle, Between(Vector3.Normalize(body.At(end) - body.At(middle)), Vector3.Normalize(from + way * far - body.At(middle))));
    }

    private static (Vector3 Fingers, Vector3 ThumbSide) Palm(IBody body, Joint hand, Joint middle, Joint index, Joint little)
    {
        var fingers = Vector3.Normalize(body.At(middle) - body.At(hand));

        return (fingers, Flat(body.At(index) - body.At(little), fingers));
    }

    private static void Turn(IBody body, Joint joint, Quaternion turn) => body.Face(joint, Quaternion.Normalize(turn * body.Facing(joint)));

    /// <summary>The part of a direction that is square to another, one meter long.</summary>
    private static Vector3 Flat(Vector3 v, Vector3 to)
    {
        var flat = v - to * Vector3.Dot(v, to);

        if (flat.LengthSquared() < 1e-8f) flat = Vector3.Cross(to, MathF.Abs(to.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX);

        return Vector3.Normalize(flat);
    }

    /// <summary>The shortest turn that takes one direction to another.</summary>
    private static Quaternion Between(Vector3 from, Vector3 to)
    {
        var dot = Vector3.Dot(from, to);

        if (dot < -0.9999f) return Quaternion.CreateFromAxisAngle(Flat(Vector3.UnitZ, from), MathF.PI);

        var cross = Vector3.Cross(from, to);

        return Quaternion.Normalize(new Quaternion(cross, 1f + dot));
    }
}
