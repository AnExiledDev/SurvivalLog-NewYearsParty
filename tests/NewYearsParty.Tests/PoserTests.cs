using System.Numerics;
using NewYearsParty.Core;
using Xunit;

namespace NewYearsParty.Tests;

/// <summary>People with sparklers, on the joints of two characters from the game.</summary>
public class PoserTests
{
    public static IEnumerable<object[]> People() => from who in new[] { "WorkingBoy", "NeighborGirl" } from person in Enumerable.Range(0, 4) select new object[] { who, person };

    [Theory]
    [MemberData(nameof(People))]
    public void Waving_keeps_arms_their_length_and_feet_off_the_ground(string who, int person)
    {
        var rest = new Body(who);
        var highest = float.MinValue;

        for (var seconds = 0f; seconds < 30f; seconds += 0.05f)
        {
            var body = new Body(who);

            Poser.Apply(body, WaveMoves.At(seconds, person, person % 2 == 1), Body.Right, Body.Ahead);

            foreach (var joint in Enum.GetValues<Joint>()) Assert.True(float.IsFinite(body.At(joint).LengthSquared()), $"{joint} at {seconds}");

            Assert.True(body.At(Joint.RightFoot).Y > rest.At(Joint.RightFoot).Y - 0.03f, $"right foot under the floor at {seconds}");
            Assert.True(body.At(Joint.LeftFoot).Y > rest.At(Joint.LeftFoot).Y - 0.03f, $"left foot under the floor at {seconds}");
            Assert.True(body.At(Joint.Head).Y > body.At(Joint.Hips).Y + 0.4f, $"bent over at {seconds}");
            highest = Math.Max(highest, body.At(Joint.RightHand).Y);
        }

        Assert.True(highest > rest.At(Joint.Head).Y, "the sparkler never went up in the air");
    }

    [Theory]
    [MemberData(nameof(People))]
    public void Hands_never_jump(string who, int person)
    {
        Vector3? was = null;

        for (var seconds = 0f; seconds < 30f; seconds += 1f / 60f)
        {
            var body = new Body(who);

            Poser.Apply(body, WaveMoves.At(seconds, person, false), Body.Right, Body.Ahead);

            var now = body.At(Joint.RightHand);

            if (was is { } before) Assert.True(Vector3.Distance(before, now) < 0.25f, $"the hand jumped {Vector3.Distance(before, now):0.00} m at {seconds:0.00}");

            was = now;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Fingers_fold_toward_the_palm(bool isRight)
    {
        // With the arms out to the sides the palms face down, so folded fingers point down.
        var body = new Body("WorkingBoy");
        var (hand, middle) = isRight ? (Joint.RightHand, Joint.RightMiddle) : (Joint.LeftHand, Joint.LeftMiddle);
        var folded = Vector3.Transform(body.At(middle) - body.At(hand), Quaternion.CreateFromAxisAngle(Poser.FoldAxis(body, isRight), MathF.PI / 2f));

        Assert.True(Vector3.Normalize(folded).Y < -0.9f, folded.ToString());
    }

    [Fact]
    public void Only_standing_people_wave()
    {
        var standing = new Body("WorkingBoy");
        var lying = new Body("WorkingBoy");

        lying.Face(Joint.Hips, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2f));

        Assert.True(Poser.IsStanding(standing));
        Assert.False(Poser.IsStanding(lying));
    }

    [Fact]
    public void A_hand_sparkler_burns_down_and_then_stops()
    {
        var fire = new Fire(1400, 1, glows: 1400);
        var sparkler = new HandSparkler("r");
        var grip = new Vector3(0f, 1.5f, 0f);
        var fresh = sparkler.Step(fire, grip, Vector3.UnitY, 1f, 1f, 0.5f, 1f / 60f);
        var nearlyOut = sparkler.Step(fire, grip, Vector3.UnitY, 0.05f, 1f, 0.5f, 1f / 60f);

        Assert.True(fresh.Y > nearlyOut.Y + 0.15f);

        for (var i = 0; i < 600; i++)
        {
            fire.Step(1f / 60f);
            sparkler.Step(fire, grip, Vector3.UnitY, 0f, 0f, 0f, 1f / 60f);
        }

        Assert.True(fire.IsOver);
    }
}
