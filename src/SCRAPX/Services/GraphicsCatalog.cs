using System.Globalization;
using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Настройки графики Rust и готовые профили. Имена команд взяты из реального client.cfg игрока (версия игры на конец 2026 года),
/// описания влияния на FPS собраны из открытых руководств игроков: независимых тестов с методикой нет, поэтому уровни влияния
/// (LOW/MEDIUM/HIGH) приблизительные, а процентов программа не обещает. Профили тоже не результат тестов.
/// </summary>
public sealed class GraphicsCatalog : IGraphicsProfileProvider
{
    private const string Screen = "SCREEN";
    private const string Rendering = "RENDERING";
    private const string Quality = "GRAPHICS QUALITY";
    private const string Mesh = "MESH QUALITY";
    private const string Effects = "IMAGE EFFECTS";

    private static readonly GraphicsOption[] OffOn = { new("False", "OFF"), new("True", "ON") };
    private static readonly GraphicsOption[] OffOn01 = { new("0", "OFF"), new("1", "ON") };
    private const string NoData = " FPS: no reliable test data found.";

    public IReadOnlyList<GraphicsSetting> Settings { get; } = Build();

    public IReadOnlyList<GraphicsProfile> Profiles { get; }

    public string DefaultProfileId => "competitive";

    public GraphicsCatalog()
    {
        Profiles = new GraphicsProfile[]
        {
            MakeProfile("potato", "POTATO", ("graphics.drawdistance", "1000"), ("graphicssettings.shadowqualitypreset", "0"), ("graphics.shadowlights", "0"),
                ("water.quality", "0"), ("water.reflections", "0"), ("grass.quality", "0"), ("tree.quality", "50"), ("tree.meshes", "20"), ("mesh.quality", "75"),
                ("terrain.quality", "0"), ("decor.quality", "0"), ("particle.quality", "0"), ("effects.ao", "False"), ("effects.bloom", "False"), ("effects.motionblur", "False"),
                ("graphics.dof", "False"), ("effects.antialiasing", "1"), ("graphics.contactshadows", "False"), ("graphics.impostorshadows", "False"), ("graphicssettings.softparticles", "False"),
                ("graphicssettings.pixellightcount", "0"), ("sss.enabled", "False"), ("graphics.advancedweather", "False"), ("graphics.af", "1"), ("graphics.volumetric_clouds", "0")),
            MakeProfile("low", "LOW", ("graphics.drawdistance", "1250"), ("graphicssettings.shadowqualitypreset", "0"), ("graphics.shadowlights", "0"),
                ("water.quality", "0"), ("water.reflections", "0"), ("grass.quality", "25"), ("tree.quality", "100"), ("tree.meshes", "50"), ("mesh.quality", "100"),
                ("terrain.quality", "50"), ("decor.quality", "25"), ("particle.quality", "20"), ("effects.ao", "False"), ("effects.bloom", "False"), ("effects.motionblur", "False"),
                ("graphics.dof", "False"), ("effects.antialiasing", "2"), ("graphics.contactshadows", "False"), ("graphics.impostorshadows", "False"), ("graphicssettings.softparticles", "False"),
                ("graphicssettings.pixellightcount", "0"), ("sss.enabled", "False"), ("graphics.af", "4")),
            MakeProfile("balanced", "BALANCED", ("graphics.drawdistance", "1500"), ("graphicssettings.shadowqualitypreset", "1"), ("graphics.shadowlights", "1"),
                ("water.quality", "1"), ("water.reflections", "0"), ("grass.quality", "50"), ("tree.quality", "150"), ("tree.meshes", "100"), ("mesh.quality", "150"),
                ("terrain.quality", "75"), ("decor.quality", "40"), ("particle.quality", "40"), ("effects.ao", "False"), ("effects.motionblur", "False"),
                ("graphics.dof", "False"), ("effects.antialiasing", "2"), ("graphics.contactshadows", "False"), ("graphicssettings.pixellightcount", "0"), ("graphics.af", "8")),
            MakeProfile("competitive", "COMPETITIVE", ("graphics.drawdistance", "1500"), ("graphicssettings.shadowqualitypreset", "0"), ("graphics.shadowlights", "0"),
                ("water.quality", "0"), ("water.reflections", "0"), ("grass.quality", "25"), ("tree.quality", "100"), ("tree.meshes", "50"), ("mesh.quality", "125"),
                ("terrain.quality", "50"), ("decor.quality", "0"), ("particle.quality", "20"), ("effects.ao", "False"), ("effects.bloom", "False"), ("effects.motionblur", "False"),
                ("effects.lensdirt", "False"), ("effects.vignet", "False"), ("effects.shafts", "False"), ("graphics.dof", "False"), ("effects.antialiasing", "2"),
                ("graphics.contactshadows", "False"), ("graphics.impostorshadows", "False"), ("graphicssettings.softparticles", "False"), ("graphicssettings.pixellightcount", "0"),
                ("sss.enabled", "False"), ("graphics.af", "4"), ("graphics.reflexmode", "2")),
            MakeProfile("ultra", "ULTRA", ("graphics.drawdistance", "2500"), ("graphicssettings.shadowqualitypreset", "3"), ("graphics.shadowlights", "3"),
                ("water.quality", "2"), ("water.reflections", "2"), ("grass.quality", "100"), ("tree.quality", "200"), ("tree.meshes", "100"), ("mesh.quality", "200"),
                ("terrain.quality", "100"), ("decor.quality", "100"), ("particle.quality", "100"), ("effects.ao", "True"), ("effects.antialiasing", "3"),
                ("graphics.contactshadows", "True"), ("graphicssettings.softparticles", "True"), ("graphics.advancedweather", "True"), ("graphics.af", "16"), ("sss.enabled", "True")),
        };
    }

    private GraphicsProfile MakeProfile(string id, string name, params (string Id, string Cfg)[] values)
    {
        var dict = new Dictionary<string, double>();
        foreach ((string sid, string cfg) in values)
        {
            GraphicsSetting? s = Settings.FirstOrDefault(x => x.Id == sid);
            if (s is null)
                throw new InvalidOperationException($"Profile {id}: unknown setting {sid}.");
            if (s.Options is { Count: > 0 } o)
            {
                int idx = -1;
                for (int i = 0; i < o.Count; i++)
                    if (string.Equals(o[i].CfgValue, cfg, StringComparison.OrdinalIgnoreCase)) idx = i;
                if (idx < 0)
                    throw new InvalidOperationException($"Profile {id}: {sid} has no option {cfg}.");
                dict[sid] = idx;
            }
            else
            {
                double v = double.Parse(cfg, CultureInfo.InvariantCulture);
                if (v < s.Min || v > s.Max)
                    throw new InvalidOperationException($"Profile {id}: {sid}={cfg} is out of range.");
                dict[sid] = v;
            }
        }
        return new GraphicsProfile(id, name, dict);
    }

    private static GraphicsSetting Slider(string cmd, string name, string desc, double min, double max, double step, ImpactLevel impact, ValueFormat fmt, string section, string load = "", string note = "")
        => new(cmd, name, desc, min, max, step, impact, fmt, cmd, section, null, load, note);

    private static GraphicsSetting Choice(string cmd, string name, string desc, GraphicsOption[] options, ImpactLevel impact, string section, string load = "", string note = "")
        => new(cmd, name, desc, 0, options.Length - 1, 1, impact, ValueFormat.OutOfMax, cmd, section, options, load, note);

    private static GraphicsSetting Toggle(string cmd, string name, string desc, ImpactLevel impact, string section, string load = "", string note = "")
        => Choice(cmd, name, desc, OffOn, impact, section, load, note);

    private static IReadOnlyList<GraphicsSetting> Build()
    {
        const ImpactLevel L = ImpactLevel.Low, M = ImpactLevel.Medium, H = ImpactLevel.High;
        return new[]
        {
            // ---- SCREEN ----
            Slider("fps.limit", "FPS LIMIT", "Caps frames per second. A cap a bit above your monitor refresh rate keeps frame times steady and the GPU cooler. FPS: no cap uses all your hardware.", 30, 500, 10, L, ValueFormat.Plain, Screen),
            Toggle("fps.limitinmenu", "LIMIT FPS IN MENU", "Caps FPS while you are in the main menu, so the game does not heat your PC there.", L, Screen),
            Toggle("fps.limitinbackground", "LIMIT FPS IN BACKGROUND", "Caps FPS while the game window is not in focus.", L, Screen),
            Choice("graphics.vsync", "V-SYNC", "Syncs frames to the monitor refresh. Removes tearing but adds input delay, so competitive players keep it off.", OffOn01, M, Screen, "GPU",
                "0 = OFF AND 1 = ON IS AN ASSUMPTION"),

            // ---- RENDERING ----
            Slider("graphics.renderscale", "RENDER SCALE", "Resolution the game renders at, as a share of your screen. Lower is faster but blurrier. FPS: one of the few settings with a direct, predictable cost.", 0.5, 1, 0.05, H, ValueFormat.Plain, Rendering, "GPU"),
            Choice("graphics.dlss", "NVIDIA DLSS", "AI upscaling for RTX cards. FPS: helps only when your graphics card is the limit. On busy servers the processor is usually the limit and DLSS then changes almost nothing.",
                new GraphicsOption[] { new("-1", "OFF"), new("0", "MAX PERFORMANCE"), new("1", "BALANCED"), new("2", "MAX QUALITY"), new("3", "ULTRA PERFORMANCE") }, M, Rendering, "GPU (RTX ONLY)",
                "NAMES OF THE VALUES COME FROM AN OLDER GUIDE • CHECK THE MODE IN THE GAME MENU"),
            Toggle("graphics.dlaa", "NVIDIA DLAA", "DLSS-style anti-aliasing at full resolution (RTX only). It improves image quality and costs FPS, it does not add any.", M, Rendering, "GPU (RTX ONLY)",
                "DESCRIPTION IS BASED ON THE NAME OF THE SETTING"),
            Toggle("graphics.dynamicrenderscale", "DYNAMIC RENDER SCALE", "Lowers the render resolution on its own when FPS drops.", L, Rendering, "GPU",
                "DESCRIPTION IS BASED ON THE NAME OF THE SETTING"),
            Choice("graphics.reflexmode", "NVIDIA REFLEX", "Reduces input delay on NVIDIA cards. It does not add FPS. ON + BOOST keeps the GPU clocks high.",
                new GraphicsOption[] { new("0", "OFF"), new("1", "ON"), new("2", "ON + BOOST") }, L, Rendering, "LATENCY", "VALUE NAMES COME FROM AN OLDER GUIDE"),

            // ---- GRAPHICS QUALITY ----
            Slider("graphicssettings.shadowqualitypreset", "SHADOW QUALITY", "Resolution and softness of shadows. FPS: the most expensive group in nearly every guide; level 0 is the cheapest.", 0, 3, 1, H, ValueFormat.OutOfMax, Quality, "GPU + CPU",
                "UPPER LIMIT 3 IS ASSUMED"),
            Slider("graphics.shadowlights", "MAX SHADOW LIGHTS", "How many lights (lamps, torches) can cast shadows at once. FPS: guides advise 0 near bases full of lamps.", 0, 3, 1, M, ValueFormat.OutOfMax, Quality, "GPU + CPU"),
            Slider("graphics.drawdistance", "DRAW DISTANCE", "How far the world is drawn. FPS: guides call it the biggest single lever; 1500-2000 is the common compromise, below 1000 is hard to play.", 500, 2500, 50, H, ValueFormat.Meters, Quality, "CPU + GPU"),
            Slider("water.quality", "WATER QUALITY", "Detail of water surface and waves. FPS: costly near the sea and rivers, almost free elsewhere.", 0, 2, 1, H, ValueFormat.OutOfMax, Quality, "GPU"),
            Slider("water.reflections", "WATER REFLECTIONS", "Reflections on the water surface. FPS: costly near water; guides give no competitive reason to keep it high.", 0, 2, 1, H, ValueFormat.OutOfMax, Quality, "GPU"),
            Toggle("graphics.contactshadows", "CONTACT SHADOWS", "Small extra shadows where objects touch." + NoData, L, Quality),
            Toggle("graphics.impostorshadows", "IMPOSTOR SHADOWS", "Cheap shadows for distant trees." + NoData, L, Quality),
            Toggle("graphics.advancedweather", "ADVANCED WEATHER", "Richer rain, fog and storm visuals. FPS: one guide advises comparing with it off during rain.", L, Quality, "GPU"),
            Slider("graphics.volumetric_clouds", "VOLUMETRIC CLOUDS", "Detail of the 3D clouds. Higher looks better, 0 should be cheapest." + NoData, 0, 2, 1, L, ValueFormat.OutOfMax, Quality, "GPU", "RANGE 0-2 IS ASSUMED"),
            Slider("graphics.giquality", "GLOBAL ILLUMINATION QUALITY", "Quality of indirect (bounced) lighting." + NoData, 0, 2, 1, L, ValueFormat.OutOfMax, Quality, "GPU", "RANGE 0-2 IS ASSUMED"),
            Slider("graphicssettings.pixellightcount", "PIXEL LIGHT COUNT", "How many lights are calculated per pixel. FPS: one guide advises 0, especially near bases full of lamps.", 0, 4, 1, M, ValueFormat.OutOfMax, Quality, "GPU", "UPPER LIMIT 4 IS ASSUMED"),
            Toggle("graphicssettings.softparticles", "SOFT PARTICLES", "Smooths the edge where smoke and fire meet the ground. One guide advises turning it off for FPS.", L, Quality, "GPU"),
            Toggle("sss.enabled", "SUBSURFACE SCATTERING", "Soft light on skin and similar materials." + NoData, L, Quality),
            Choice("graphics.af", "ANISOTROPIC FILTERING", "Sharpness of textures seen at an angle (the ground). FPS: costs very little on modern cards.",
                new GraphicsOption[] { new("1", "1x"), new("2", "2x"), new("4", "4x"), new("8", "8x"), new("16", "16x") }, L, Quality, "GPU"),
            Slider("graphics.parallax", "PARALLAX MAPPING", "Fake depth on textured surfaces." + NoData, 0, 2, 1, L, ValueFormat.OutOfMax, Quality, "GPU", "RANGE 0-2 IS ASSUMED"),

            // ---- MESH QUALITY ----
            Slider("mesh.quality", "OBJECT QUALITY", "Detail of buildings, props and other objects. FPS: guides call it the key setting for fights and big bases because it loads the processor.", 0, 200, 5, H, ValueFormat.OutOfMax, Mesh, "CPU"),
            Slider("tree.quality", "TREE QUALITY", "Detail and distance of trees. FPS: medium cost; too low makes trees pop in.", 0, 200, 5, M, ValueFormat.OutOfMax, Mesh, "CPU + GPU"),
            Slider("tree.meshes", "MAX TREE MESHES", "How many full 3D trees are drawn before cheaper ones replace them. FPS: medium cost.", 0, 100, 5, M, ValueFormat.OutOfMax, Mesh, "CPU + GPU"),
            Slider("terrain.quality", "TERRAIN QUALITY", "Detail of the ground mesh." + NoData, 0, 100, 5, L, ValueFormat.OutOfMax, Mesh, "GPU"),
            Slider("grass.quality", "GRASS QUALITY", "Density and distance of grass. FPS: medium cost, mostly on the GPU.", 0, 100, 5, M, ValueFormat.OutOfMax, Mesh, "GPU"),
            Slider("decor.quality", "DECOR QUALITY", "Small rocks and ground clutter." + NoData, 0, 100, 5, L, ValueFormat.OutOfMax, Mesh, "CPU + GPU"),
            Slider("particle.quality", "PARTICLE QUALITY", "Amount of smoke, sparks and fire particles. FPS: matters most during raids and fights.", 0, 100, 5, M, ValueFormat.OutOfMax, Mesh, "GPU + CPU"),
            Toggle("grass.displacement", "GRASS DISPLACEMENT", "Grass bends when you walk through it. FPS: guides say it costs processor time; off is cheaper.", L, Mesh, "CPU"),

            // ---- IMAGE EFFECTS ----
            Choice("effects.antialiasing", "ANTI-ALIASING", "Smooths jagged edges. FXAA is cheapest, SMAA is a good balance, TSSAA is the heaviest. FPS: low to medium cost.",
                new GraphicsOption[] { new("0", "OFF"), new("1", "FXAA"), new("2", "SMAA"), new("3", "TSSAA") }, L, Effects, "GPU", "VALUE NAMES COME FROM ONE COMMUNITY GUIDE"),
            Toggle("effects.ao", "AMBIENT OCCLUSION", "Darkens corners and contact areas for depth. FPS: low to medium cost; guides turn it off for FPS.", L, Effects, "GPU"),
            Toggle("effects.bloom", "BLOOM", "Glow around bright lights. Guides turn it off for clarity." + NoData, L, Effects, "GPU"),
            Toggle("effects.lensdirt", "LENS DIRT", "Dirty-lens effect around bright lights." + NoData, L, Effects),
            Toggle("effects.motionblur", "MOTION BLUR", "Blurs the picture when you turn fast. Guides turn it off for clarity and a little FPS.", L, Effects, "GPU"),
            Toggle("effects.shafts", "SUN SHAFTS", "Visible light beams from the sun." + NoData, L, Effects, "GPU"),
            Toggle("effects.sharpen", "SHARPEN", "Adds sharpness to the final image." + NoData, L, Effects),
            Toggle("effects.vignet", "VIGNETTE", "Darkens the screen corners." + NoData, L, Effects),
            Toggle("graphics.dof", "DEPTH OF FIELD", "Blurs what is out of focus. Turn it off for a clear picture." + NoData, L, Effects, "GPU"),
            Toggle("effects.otherplayerslightflares", "OTHER PLAYERS LIGHT FLARES", "Light flares from other players' lights." + NoData, L, Effects),
            Toggle("global.showblood", "SHOW BLOOD", "Blood effects when someone is hit." + NoData, L, Effects),
            Slider("effects.maxgibs", "MAX GIBS", "Maximum number of debris pieces from destroyed objects. FPS: 0 helps during raids.", 0, 1000, 50, M, ValueFormat.OutOfMax, Effects, "CPU + GPU"),
        };
    }
}
