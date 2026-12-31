using System.Numerics;
using NewYearsParty.Core;

namespace NewYearsParty.Tests;

/// <summary>A skeleton with the joints of one of the game's people, standing with arms out and facing +z.</summary>
internal sealed class Body : IBody
{
    public static readonly Vector3 Right = Vector3.UnitX;
    public static readonly Vector3 Ahead = Vector3.UnitZ;

    private static readonly int[] Parents = { -1, 0, 1, 2, 3, 2, 5, 6, 7, 7, 7, 2, 11, 12, 13, 13, 13, 0, 17, 18, 0, 20, 21 };

    private static readonly Dictionary<string, Vector3[]> People = new()
    {
        ["WorkingBoy"] = new[]
        {
            new Vector3(0.0000f, 0.9959f, 0.0000f),
            new Vector3(0.0063f, 1.1072f, -0.0042f),
            new Vector3(0.0077f, 1.2224f, -0.0063f),
            new Vector3(0.0048f, 1.5471f, -0.0345f),
            new Vector3(0.0033f, 1.6169f, -0.0235f),
            new Vector3(0.2184f, 1.4615f, -0.0367f),
            new Vector3(0.4755f, 1.4539f, -0.0410f),
            new Vector3(0.7333f, 1.4495f, -0.0406f),
            new Vector3(0.8409f, 1.4521f, -0.0348f),
            new Vector3(0.8353f, 1.4511f, -0.0081f),
            new Vector3(0.8341f, 1.4483f, -0.0833f),
            new Vector3(-0.2112f, 1.4659f, -0.0372f),
            new Vector3(-0.4691f, 1.4519f, -0.0422f),
            new Vector3(-0.7431f, 1.4526f, -0.0410f),
            new Vector3(-0.8487f, 1.4596f, -0.0313f),
            new Vector3(-0.8413f, 1.4585f, -0.0028f),
            new Vector3(-0.8380f, 1.4554f, -0.0803f),
            new Vector3(0.0937f, 0.9445f, 0.0111f),
            new Vector3(0.1126f, 0.5342f, -0.0048f),
            new Vector3(0.1210f, 0.1190f, -0.0195f),
            new Vector3(-0.1049f, 0.9531f, 0.0134f),
            new Vector3(-0.1194f, 0.5388f, -0.0014f),
            new Vector3(-0.1369f, 0.1161f, -0.0195f),
        },
        ["NeighborGirl"] = new[]
        {
            new Vector3(0.0000f, 0.9951f, 0.0000f),
            new Vector3(0.0009f, 1.0859f, -0.0089f),
            new Vector3(-0.0000f, 1.1840f, -0.0180f),
            new Vector3(-0.0047f, 1.4340f, -0.0386f),
            new Vector3(-0.0063f, 1.5044f, -0.0175f),
            new Vector3(0.1592f, 1.3918f, -0.0441f),
            new Vector3(0.3891f, 1.3722f, -0.0595f),
            new Vector3(0.6340f, 1.3744f, -0.0488f),
            new Vector3(0.7252f, 1.3771f, -0.0457f),
            new Vector3(0.7241f, 1.3754f, -0.0245f),
            new Vector3(0.7154f, 1.3709f, -0.0814f),
            new Vector3(-0.1623f, 1.3911f, -0.0476f),
            new Vector3(-0.3971f, 1.3808f, -0.0595f),
            new Vector3(-0.6398f, 1.3813f, -0.0535f),
            new Vector3(-0.7265f, 1.3801f, -0.0536f),
            new Vector3(-0.7222f, 1.3791f, -0.0322f),
            new Vector3(-0.7179f, 1.3736f, -0.0875f),
            new Vector3(0.0881f, 0.9458f, 0.0105f),
            new Vector3(0.0885f, 0.5226f, 0.0024f),
            new Vector3(0.1015f, 0.1057f, -0.0119f),
            new Vector3(-0.0911f, 0.9473f, 0.0106f),
            new Vector3(-0.0760f, 0.5202f, 0.0028f),
            new Vector3(-0.0791f, 0.1015f, -0.0095f),
        },
    };

    private readonly Vector3[] _rest;
    private readonly Quaternion[] _turns = Enumerable.Repeat(Quaternion.Identity, Parents.Length).ToArray();
    private Vector3 _hips;

    public Body(string who)
    {
        _rest = People[who];
        _hips = _rest[0];
    }

    public Vector3 At(Joint joint)
    {
        var i = (int)joint;

        return i == 0 ? _hips : At((Joint)Parents[i]) + Vector3.Transform(_rest[i] - _rest[Parents[i]], Facing((Joint)Parents[i]));
    }

    public Quaternion Facing(Joint joint) => (int)joint == 0 ? _turns[0] : Facing((Joint)Parents[(int)joint]) * _turns[(int)joint];

    public void Face(Joint joint, Quaternion facing) =>
        _turns[(int)joint] = (int)joint == 0 ? facing : Quaternion.Inverse(Facing((Joint)Parents[(int)joint])) * facing;

    public void MoveHips(Vector3 at) => _hips = at;
}
