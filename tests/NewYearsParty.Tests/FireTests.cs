using System.Diagnostics;
using System.Numerics;
using NewYearsParty.Core;
using Xunit;
using Xunit.Abstractions;

namespace NewYearsParty.Tests;

/// <summary>Runs whole fireworks the way the game does and looks at what would be drawn.</summary>
public class FireTests
{
    private const float Step = 1f / 60f;

    private static readonly Eye Camera = new(new Vector3(0f, 9f, -14f), Vector3.UnitX, Vector3.Normalize(new Vector3(0f, 0.8f, 0.6f)), 0.001f);

    private readonly ITestOutputHelper _output;

    public FireTests(ITestOutputHelper output) => _output = output;

    public static IEnumerable<object[]> Shows()
    {
        foreach (var kind in Pieces.Kinds.Where(Pieces.IsFirework))
            for (var style = 0; style < kind.Versions.Length; style++) yield return new object[] { kind.Key, style };
    }

    [Theory]
    [MemberData(nameof(Shows))]
    public void Every_show_burns_draws_and_ends(string key, int style)
    {
        var show = New(key, style);
        var shape = new FireShape();
        var watch = new Stopwatch();
        var (seconds, frames, drawn, most, slowest) = (0f, 0, 0, 0, 0d);

        while (!show.IsOver && seconds < show.Length + 20f)
        {
            watch.Restart();
            show.Step(Step);
            shape.Clear();
            shape.AddLights(show.Fire, Camera);
            slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds);
            seconds += Step;
            frames++;
            most = Math.Max(most, shape.Corners);

            if (shape.Corners > 0) drawn++;

            for (var i = 0; i < shape.Corners; i += 97) Assert.True(float.IsFinite(shape.Places[i].LengthSquared()));

            Assert.InRange(shape.Corners, 0, 65535);
        }

        _output.WriteLine($"{key} {style}: {seconds:0.0} s, {most} corners at most, slowest frame {slowest:0.0} ms");
        Assert.True(show.IsOver, "it never went out");
        Assert.True(drawn > frames * 0.7f, $"only {drawn} of {frames} frames had anything to see");
        Assert.True(most > 1500, $"only {most} corners at the brightest");
    }

    [Fact]
    public void Rockets_are_heard_when_they_start_and_burst()
    {
        var show = New("rockets", 0);
        var heard = new List<Bang>();

        show.Heard = (bang, _, _) => heard.Add(bang);

        while (show.Fire.Now < show.Length) show.Step(Step);

        Assert.Contains(Bang.Launch, heard);
        Assert.True(heard.Count(bang => bang == Bang.Burst) >= heard.Count(bang => bang == Bang.Launch) / 2);
    }

    [Fact]
    public void A_paused_game_holds_the_show_where_it_is()
    {
        var show = New("fountain", 0);

        for (var i = 0; i < 120; i++) show.Step(Step);

        var now = show.Fire.Now;

        for (var i = 0; i < 120; i++) show.Step(0f);

        Assert.Equal(now, show.Fire.Now);
    }

    [Fact]
    public void The_bangs_can_be_heard_and_never_clip()
    {
        var bangs = new Bangs();
        var buffer = new float[4096];

        for (var i = 0; i < 30; i++) bangs.Add(Bang.Burst, 1f, 0f);

        bangs.SetHiss(1f);

        var loudest = 0f;

        for (var i = 0; i < 40; i++)
        {
            bangs.Mix(buffer);
            loudest = Math.Max(loudest, buffer.Max(MathF.Abs));
        }

        Assert.InRange(loudest, 0.2f, 1f);
    }

    [Fact]
    public void Silence_stays_silent()
    {
        var buffer = Enumerable.Repeat(1f, 4096).ToArray();

        new Bangs().Mix(buffer);

        Assert.All(buffer, sample => Assert.Equal(0f, sample));
    }

    private static Firework New(string key, int style) => key switch
    {
        "fountain" => new Fountain(style, 24f, 5),
        "rockets" => new Rockets(style, 5),
        _ => new Sparklers(style, 40f, 5),
    };
}
