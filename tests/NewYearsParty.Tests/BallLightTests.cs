using System.Numerics;
using NewYearsParty.Core;
using Xunit;

namespace NewYearsParty.Tests;

/// <summary>The mirror ball's spots lie on the walls and the floor of the room it hangs in.</summary>
public class BallLightTests
{
    private const float Half = 3f;

    private static readonly Vector3 Ball = new(10f, 2.2f, -4f);

    [Fact]
    public void Spots_lie_on_the_room_and_move()
    {
        var early = Draw(1f);
        var later = Draw(2f);

        Assert.True(early.Corners > 200, $"{early.Corners} corners");

        // Places are measured from the ball, so the spots are at the walls and the floor around it.
        for (var i = 0; i < early.Corners; i++)
        {
            var at = early.Places[i];
            var fromSurface = new[] { Half - MathF.Abs(at.X), Half - MathF.Abs(at.Z), at.Y + Ball.Y }.Min(MathF.Abs);

            Assert.True(fromSurface < 0.6f, $"a spot hangs in the air at {at}");
        }

        Assert.NotEqual(early.Places[0], later.Places[0]);
    }

    [Fact]
    public void With_no_walls_there_are_no_spots()
    {
        var shape = new FireShape();

        new BallLight(0).AddSpots(shape, (Vector3 _, Vector3 _, float _, out Vector3 at, out Vector3 facing) =>
        {
            at = facing = default;

            return false;
        }, Ball, Ball + new Vector3(0f, 5f, -5f), 1f, 1f);

        Assert.Equal(0, shape.Corners);
    }

    private static FireShape Draw(float seconds)
    {
        var shape = new FireShape();

        new BallLight(0).AddSpots(shape, Room, Ball, Ball + new Vector3(0f, 5f, -5f), seconds, 1f);

        return shape;
    }

    private static bool Room(Vector3 from, Vector3 way, float reach, out Vector3 at, out Vector3 facing)
    {
        var best = reach;

        facing = default;

        foreach (var (normal, offset) in new[] { (Vector3.UnitY, 0f), (Vector3.UnitX, Ball.X - Half), (-Vector3.UnitX, -Ball.X - Half), (Vector3.UnitZ, Ball.Z - Half), (-Vector3.UnitZ, -Ball.Z - Half) })
        {
            var speed = Vector3.Dot(way, normal);

            if (speed >= -1e-5f) continue;

            var far = (offset - Vector3.Dot(from, normal)) / speed;

            if (far > 0f && far < best) (best, facing) = (far, normal);
        }

        at = from + way * best;

        return facing != default;
    }
}
