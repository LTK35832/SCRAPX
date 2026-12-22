using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// ДЕМОНСТРАЦИОННЫЕ данные для визуальной проверки интерфейса.
/// Значения не проверены на соответствие актуальной версии RUST и не считаются оптимальными настройками.
/// </summary>
public sealed class DemoGraphicsProfileProvider : IGraphicsProfileProvider
{
    public const string GraphicsQuality = "graphics_quality";
    public const string DrawDistance = "draw_distance";
    public const string ShadowQuality = "shadow_quality";
    public const string ParticleQuality = "particle_quality";
    public const string ObjectQuality = "object_quality";
    public const string TreeQuality = "tree_quality";
    public const string WaterQuality = "water_quality";
    public const string MotionBlur = "motion_blur";

    public IReadOnlyList<GraphicsSetting> Settings { get; } = new GraphicsSetting[]
    {
        new(GraphicsQuality, "GRAPHICS QUALITY", "Controls overall texture resolution and shader complexity",
            0, 6, 1, ImpactLevel.High, ValueFormat.OutOfMax),
        new(DrawDistance, "DRAW DISTANCE", "Maximum render distance for terrain, bases, and players",
            500, 2000, 50, ImpactLevel.Medium, ValueFormat.Meters),
        new(ShadowQuality, "SHADOW QUALITY", "Affects shadow map resolution, softness, and distance",
            0, 4, 1, ImpactLevel.High, ValueFormat.OutOfMax),
        new(ParticleQuality, "PARTICLE QUALITY", "Detail level of explosions, sparks, smoke, and fire",
            0, 3, 1, ImpactLevel.Medium, ValueFormat.OutOfMax),
        new(ObjectQuality, "OBJECT QUALITY", "Detail level of player-built structures and world objects",
            0, 200, 5, ImpactLevel.Low, ValueFormat.OutOfMax),
        new(TreeQuality, "TREE QUALITY", "Tree render distance, canopy density, and LOD quality",
            0, 200, 5, ImpactLevel.Medium, ValueFormat.OutOfMax),
        new(WaterQuality, "WATER QUALITY", "Controls water waves, reflections, and shoreline foam",
            0, 3, 1, ImpactLevel.Low, ValueFormat.OutOfMax),
        new(MotionBlur, "MOTION BLUR", "Screen blur during fast camera turns; disable for clarity",
            0, 1, 1, ImpactLevel.Low, ValueFormat.OutOfMax),
    };

    public IReadOnlyList<GraphicsProfile> Profiles { get; } = new GraphicsProfile[]
    {
        Profile("potato", "POTATO", 0, 500, 0, 0, 20, 10, 0, 0),
        Profile("low", "LOW", 1, 800, 0, 1, 50, 30, 0, 0),
        Profile("balanced", "BALANCED", 3, 1200, 2, 2, 100, 100, 2, 0),
        Profile("competitive", "COMPETITIVE", 4, 1500, 1, 1, 120, 80, 1, 0),
        Profile("ultra", "ULTRA", 6, 2000, 4, 3, 200, 200, 3, 1),
    };

    public string DefaultProfileId => "competitive";

    private static GraphicsProfile Profile(
        string id, string name,
        double quality, double distance, double shadow, double particle,
        double objects, double trees, double water, double blur)
        => new(id, name, new Dictionary<string, double>
        {
            [GraphicsQuality] = quality,
            [DrawDistance] = distance,
            [ShadowQuality] = shadow,
            [ParticleQuality] = particle,
            [ObjectQuality] = objects,
            [TreeQuality] = trees,
            [WaterQuality] = water,
            [MotionBlur] = blur,
        });
}
