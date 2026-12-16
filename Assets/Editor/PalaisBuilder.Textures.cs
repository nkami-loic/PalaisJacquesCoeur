using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Textures peintes par le code (aucun fichier externe, aucun droit d'auteur).
public static partial class PalaisBuilder
{
    const int N = 512;

    static float Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }

    static float Noise(float u, float v, float f) => Mathf.PerlinNoise(u * f + 11.3f, v * f + 5.7f);

    /// Blocs en quinconce : renvoie l'index du bloc et la distance au joint (0..1).
    static (int, int, float) Blocks(float u, float v, int cols, int rows, float joint)
    {
        int row = Mathf.FloorToInt(v * rows);
        float x = u * cols + (row % 2) * 0.5f;
        int col = Mathf.FloorToInt(x) % cols;
        float du = Mathf.Min(x - Mathf.Floor(x), 1 - (x - Mathf.Floor(x))) / cols;
        float y = v * rows - row;
        float dv = Mathf.Min(y, 1 - y) / rows;
        return (col, row, Mathf.Clamp01(Mathf.Min(du, dv) / joint));
    }

    static Texture2D Save(string name, Color[] px, bool normal = false, bool clamp = false)
    {
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        string path = $"{Root}/Textures/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        imp.alphaIsTransparency = clamp;
        imp.anisoLevel = 4;
        imp.maxTextureSize = 512;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// Vraie lune : disque gris clair aux mers sombres et petits crateres, bord assombri, et un halo bleute
    /// autour. Elle est posee loin, dans l'axe de la lumiere de lune, et tournee vers la cour.
    static void Moon(Vector3 toMoon)
    {
        toMoon.Normalize();
        var disc = Save("lune", Paint((u, v) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float alpha = Mathf.Clamp01((1f - r) * 60f);
            float seas = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.68f, Mathf.PerlinNoise(u * 3.2f + 11f, v * 3.2f + 4f)));
            float craters = Mathf.PerlinNoise(u * 26f + 3f, v * 26f + 9f) * 0.7f + Mathf.PerlinNoise(u * 60f, v * 60f) * 0.3f;
            float val = 0.95f - seas * 0.3f - Mathf.Max(0, craters - 0.55f) * 0.35f;
            val *= Mathf.Lerp(1f, 0.8f, r * r * r);
            return new Color(val * 0.97f, val * 0.98f, val, alpha);
        }), false, true);
        var glow = Save("lune_halo", Paint((u, v) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float a = Mathf.Clamp01(1f - r);
            return new Color(0.75f, 0.82f, 1f, a * a * a * 0.45f);
        }), false, true);

        Material Transparent(string name, Texture2D tex)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 50;
            AssetDatabase.CreateAsset(m, $"{Root}/Materials/{name}.mat");
            return m;
        }
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var root = new GameObject("Lune").transform;
        root.SetPositionAndRotation(toMoon * 85f + Vector3.up * 1.7f, Quaternion.LookRotation(toMoon));
        foreach (var (name, mat, size, depth) in new[] { ("Halo", Transparent("LuneHalo", glow), 26f, 0.5f), ("Disque", Transparent("LuneDisque", disc), 7.5f, 0f) })
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.transform.localPosition = Vector3.forward * depth;
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    static Color[] Paint(Func<float, float, Color> f)
    {
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = f((x + 0.5f) / N, (y + 0.5f) / N);
        return px;
    }

    static Texture2D NormalFrom(string name, Func<float, float, float> height, float strength)
    {
        var h = new float[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                h[y * N + x] = height((x + 0.5f) / N, (y + 0.5f) / N);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N];
                float dy = h[((y + 1) % N) * N + x] - h[((y + N - 1) % N) * N + x];
                var n = new Vector3(-dx * strength, -dy * strength, 1).normalized;
                px[y * N + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
            }
        return Save(name, px, true);
    }

    static Material Lit(string name, Color color, Texture2D albedo = null, Texture2D normal = null,
        float smooth = 0.12f, float metal = 0, Color? glow = null, Texture2D glowMap = null)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        if (albedo) m.SetTexture("_BaseMap", albedo);
        if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (glow.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow.Value);
            if (glowMap) m.SetTexture("_EmissionMap", glowMap);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        AssetDatabase.CreateAsset(m, $"{Root}/Materials/{name}.mat");
        return m;
    }

    static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1);

    static void Masonry(string name, Color baseColor, Color mortar, int cols, int rows, float joint,
        out Texture2D albedo, out Texture2D normal, bool round = false)
    {
        albedo = Save(name, Paint((u, v) =>
        {
            float wu = u, wv = v;
            if (round) { wu = Mathf.Repeat(u + (Noise(u, v, 9) - .5f) * .05f, 1); wv = Mathf.Repeat(v + (Noise(v, u, 9) - .5f) * .05f, 1); }
            var (c, r, d) = Blocks(wu, wv, cols, rows, joint);
            float tone = 0.82f + 0.3f * Hash(c, r) + (Noise(u, v, 24) - .5f) * .22f + (Noise(u, v, 90) - .5f) * .12f;
            return Color.Lerp(mortar, Shade(baseColor, tone), Mathf.SmoothStep(0, 1, d));
        }));
        normal = NormalFrom(name + "_n", (u, v) =>
        {
            float wu = u, wv = v;
            if (round) { wu = Mathf.Repeat(u + (Noise(u, v, 9) - .5f) * .05f, 1); wv = Mathf.Repeat(v + (Noise(v, u, 9) - .5f) * .05f, 1); }
            var (_, _, d) = Blocks(wu, wv, cols, rows, round ? joint * 2.5f : joint);
            return Mathf.SmoothStep(0, 1, d) + Noise(u, v, 40) * .25f;
        }, 3.5f);
    }

    // Emblemes : coeur, coquille Saint-Jacques.
    static bool Heart(float x, float y) { float a = x * x + y * y - 1; return a * a * a - x * x * y * y * y <= 0; }

    static float Shell(float x, float y)
    {
        float yy = y + 0.8f, r = Mathf.Sqrt(x * x + yy * yy), a = Mathf.Atan2(x, yy);
        bool hinge = Mathf.Abs(x) < 0.45f && y < -0.65f && y > -0.9f;
        if (!hinge && (Mathf.Abs(a) > 1.15f || r > 1.55f + 0.08f * Mathf.Cos(a * 16))) return 0;
        return 0.75f + 0.25f * Mathf.Abs(Mathf.Cos(a * 8));
    }

    static void BuildMaterials()
    {
        Masonry("pierre", Palette.Stone, Shade(Palette.StoneDark, .7f), 4, 6, .006f, out var sa, out var sn);
        stone = Lit("Pierre", Color.white, sa, sn);
        stoneDark = Lit("PierreSombre", new Color(.68f, .66f, .64f), sa, sn);
        Masonry("paves", Shade(Palette.StoneDark, .85f), Shade(Palette.StoneDark, .3f), 9, 9, .012f, out var ca, out var cn, true);
        cobble = Lit("Paves", Color.white, ca, cn, 0.35f);
        Masonry("ardoise", Palette.Slate, Shade(Palette.Slate, .35f), 8, 14, .006f, out var la, out var ln);
        slate = Lit("Ardoise", Color.white, la, ln, 0.4f);

        var woodAlbedo = Save("bois", Paint((u, v) =>
        {
            float grain = Noise(u * 1.5f, v * 14, 3) * .5f + Noise(u * 3, v * 60, 2) * .3f;
            float plank = Mathf.Abs(Mathf.Repeat(v * 4, 1) - .5f) > .47f ? .55f : 1;
            return Shade(Palette.Wood, (0.75f + grain * .65f) * plank);
        }));
        wood = Lit("Bois", Color.white, woodAlbedo, null, 0.25f);

        var tileAlbedo = Save("dallage", Paint((u, v) =>
        {
            float a = u * 8, b = v * 8;
            int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b);
            var c = (i + j) % 2 == 0 ? Palette.Hex("#8A4A30") : Palette.Hex("#C7A66E");
            float edge = Mathf.Min(Mathf.Min(a - i, i + 1 - a), Mathf.Min(b - j, j + 1 - b));
            float motif = Mathf.Abs(a - i - .5f) + Mathf.Abs(b - j - .5f) < .2f ? 1.18f : 1;
            return Shade(c, (edge < .03f ? .45f : .85f + .25f * Hash(i, j)) * motif + (Noise(u, v, 30) - .5f) * .15f);
        }));
        var tileNormal = NormalFrom("dallage_n", (u, v) => Mathf.Clamp01(Mathf.Min(Mathf.Abs(u * 8 - Mathf.Round(u * 8)), Mathf.Abs(v * 8 - Mathf.Round(v * 8))) * 20), 1.5f);
        tiles = Lit("Dallage", Color.white, tileAlbedo, tileNormal, 0.45f);

        Masonry("enduit", Palette.Hex("#C3AD85"), Palette.Hex("#A8936F"), 3, 7, .004f, out var pa, out var pn);
        plaster = Lit("Enduit", Color.white, pa, pn);

        linen = Lit("Lin", Palette.Linen);
        gold = Lit("Or", Palette.Gold, null, null, 0.55f, 0.6f, Shade(Palette.Gold, .08f));
        red = Lit("Rouge", Palette.Red, null, null, 0.2f);
        blue = Lit("Bleu", Palette.Blue, null, null, 0.25f);
        iron = Lit("Fer", new Color(.06f, .055f, .05f), null, null, 0.3f, 0.5f);

        var leadGlass = Save("vitre", Paint((u, v) =>
        {
            float a = (u + v) * 7, b = (u - v) * 7;
            bool lead = Mathf.Abs(a - Mathf.Round(a)) < .06f || Mathf.Abs(b - Mathf.Round(b)) < .06f;
            return lead ? new Color(.05f, .03f, .02f) : Shade(Palette.WindowGlow, .55f + .7f * Hash(Mathf.RoundToInt(a + 40), Mathf.RoundToInt(b + 40)));
        }));
        glassWarm = Lit("VitreAllumee", Color.black, leadGlass, null, 0.6f, 0, Color.white * 1.35f, leadGlass);

        var jewels = new[] { Palette.Blue, Palette.Red, Palette.Gold, Palette.Hex("#1F7A4A"), Palette.Hex("#5B2E86"), Palette.Hex("#2F6FD0") };
        var mosaic = Save("vitrail", Paint((u, v) =>
        {
            float gx = u * 5, gy = v * 10;
            int i = Mathf.FloorToInt(gx), j = Mathf.FloorToInt(gy);
            float d = Mathf.Abs(gx - i - .5f) + Mathf.Abs(gy - j - .5f);
            if (Mathf.Abs(d - .5f) < .05f || u < .03f || u > .97f) return new Color(.02f, .02f, .02f);
            int k = d < .5f ? (int)(Hash(i, j) * 6) : (int)(Hash(i + 99, j + 31) * 2) * 5;
            return Shade(jewels[Mathf.Clamp(k, 0, 5)], .9f + .5f * Noise(u, v, 30));
        }), false, true);
        stained = Lit("Vitrail", Color.black, mosaic, null, 0.6f, 0, Color.white * 1.6f, mosaic);

        // Le vitrail au navire : clin d'oeil au commerce maritime de Jacques Coeur.
        var ship = Save("vitrail_navire", Paint((u, v) =>
        {
            float gx = u * 9 + Noise(u, v, 6) * .8f, gy = v * 13 + Noise(v, u, 6) * .8f;
            bool lead = Mathf.Abs(gx - Mathf.Round(gx)) < .05f || Mathf.Abs(gy - Mathf.Round(gy)) < .05f;
            Color c = v > .42f ? Color.Lerp(Palette.Hex("#3B7FE0"), Palette.Blue, v) : Palette.Hex("#147A6E");
            if (v < .42f && Mathf.Sin(u * 38 + v * 22) > .55f) c = Palette.Hex("#45C0B0");
            float hull = Mathf.Abs(u - .5f);
            if (v > .26f && v < .40f && hull < .22f + (v - .26f) * 1.2f) c = Palette.Hex("#7A4A20");
            foreach (var mx in new[] { .36f, .53f, .68f })
            {
                if (Mathf.Abs(u - mx) < .008f && v > .4f && v < .78f) c = Palette.Hex("#3A2410");
                float sx = (u - mx) / .085f, sy = (v - .6f) / .12f;
                if (Mathf.Abs(sx + .25f * (1 - sy * sy)) < .85f && Mathf.Abs(sy) < 1) c = Palette.Linen;
                if (Heart((u - mx) / .032f, (v - .6f) / .032f)) c = Palette.Red;
            }
            if (Shell((u - .5f) / .13f, (v - .86f) / .13f) > 0) c = Palette.Gold;
            return lead || u < .025f || u > .975f ? new Color(.02f, .02f, .02f) : Shade(c, .85f + .4f * Noise(u, v, 40));
        }), false, true);
        stainedShip = Lit("VitrailNavire", Color.black, ship, null, 0.6f, 0, Color.white * 1.6f, ship);

        // Armoiries de Jacques Coeur en vitrail : d'azur a la fasce d'or chargee de trois coquilles de sable,
        // accompagnee de trois coeurs de gueules (armorial du Berry ; disposition 2 et 1 choisie, non precisee par la source).
        var armsTex = Save("vitrail_armoiries", Paint((u, v) =>
        {
            float x = (u - .5f) / .36f;                      // -1..1 sur la largeur de l'ecu
            float top = .9f, bottom = .1f, sides = .42f;
            bool inShield = Mathf.Abs(x) <= 1 && v <= top &&
                (v >= sides || (v - bottom) / (sides - bottom) >= Mathf.Pow(Mathf.Abs(x), 1.6f));
            float edge = Mathf.Min(1 - Mathf.Abs(x), top - v);
            if (!inShield) return Shade(Palette.WindowGlow, .45f + .5f * Noise(u, v, 9));
            if (edge < .03f) return new Color(.05f, .03f, .02f);
            Color c = Palette.Blue;
            if (v > .5f && v < .64f)
            {
                c = Palette.Gold;
                foreach (var sx in new[] { .34f, .5f, .66f })
                    if (Shell((u - sx) / .045f, (v - .565f) / .045f) > 0) c = new Color(.03f, .03f, .03f);
            }
            foreach (var (hx, hy) in new[] { (.38f, .76f), (.62f, .76f), (.5f, .32f) })
                if (Heart((u - hx) / .06f, (v - hy) / .06f)) c = Palette.Red;
            return Shade(c, .85f + .35f * Noise(u, v, 40));
        }), false, true);
        arms = Lit("VitrailArmoiries", Color.black, armsTex, null, 0.6f, 0, Color.white * 1.4f, armsTex);

        // Tympan du vitrail de la chapelle : une grande fleur de lys accostee de deux coeurs (motif atteste).
        var lys = Save("vitrail_tympan", Paint((u, v) =>
        {
            float gx = u * 10 + Noise(u, v, 5) * .6f, gy = v * 8 + Noise(v, u, 5) * .6f;
            bool lead = Mathf.Abs(gx - Mathf.Round(gx)) < .04f || Mathf.Abs(gy - Mathf.Round(gy)) < .04f;
            Color c = Palette.Blue;
            float x = u - .5f, ax = Mathf.Abs(x);
            // Petale central en amande, petales lateraux recourbes, bande et pied.
            bool center = v > .38f && v < .9f && ax < .07f * Mathf.Sin(Mathf.PI * (v - .38f) / .52f) + .01f;
            // Petales lateraux : ils montent depuis la bande puis s'enroulent vers l'exterieur et retombent.
            float dx = ax - .15f, dy = v - .5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            float k = Mathf.Clamp01((ang + 60f) / 240f);
            bool side = (ang > -60f || ang > 170f) && Mathf.Abs(r - .085f) < .012f + .024f * k;
            bool band = v > .36f && v < .42f && ax < .13f;
            bool foot = v > .16f && v < .36f && ax < .05f * (1 - (.36f - v) * 2.2f) + .02f && ax < .06f;
            if (center || side || band || foot) c = Palette.Gold;
            foreach (var hx in new[] { .16f, .84f })
                if (Heart((u - hx) / .075f, (v - .52f) / .075f)) c = Palette.Red;
            return lead && c == Palette.Blue ? new Color(.02f, .02f, .02f) : Shade(c, .85f + .4f * Noise(u, v, 40));
        }), false, true);
        tympan = Lit("VitrailTympan", Color.black, lys, null, 0.6f, 0, Color.white * 1.6f, lys);

        Color Emblem(float u, float v, Color field, float aspect)
        {
            float Y = v * aspect;
            if (Heart((u - .5f) / .17f, (Y - aspect * .62f) / .17f)) return Palette.Gold;
            foreach (var cx in new[] { .26f, .74f })
            {
                float s = Shell((u - cx) / .11f, (Y - aspect * .28f) / .11f);
                if (s > 0) return Shade(Palette.Linen, s);
            }
            return field;
        }
        var bannerTex = Save("banniere", Paint((u, v) =>
        {
            var c = Emblem(u, v, Palette.Red, 1.85f);
            if (u < .07f || u > .93f || v < .04f || v > .96f) c = Palette.Gold;
            return Shade(c, .85f + .3f * Noise(u * 4, v, 6));
        }), false, true);
        banner = Lit("Banniere", Color.white, bannerTex, null, 0.1f, 0, Color.white * 0.12f, bannerTex);

        var tapestryTex = Save("tenture", Paint((u, v) =>
        {
            float a = u * 5 + (Mathf.FloorToInt(v * 7) % 2) * .5f, b = v * 7;
            float x = Mathf.Repeat(a, 1) - .5f, y = Mathf.Repeat(b, 1) - .5f;
            bool alt = (Mathf.FloorToInt(a) + Mathf.FloorToInt(b)) % 2 == 0;
            Color c = Palette.Blue;
            if (alt && Heart(x / .26f, y / .26f)) c = Palette.Red;
            if (!alt && Shell(x / .24f, y / .24f) > 0) c = Palette.Gold;
            if (u < .1f || u > .9f || v < .08f || v > .92f) c = Mathf.Sin((u + v) * 90) > 0 ? Palette.Gold : Palette.Red;
            return Shade(c, .75f + .4f * Noise(u * 40, v * 3, 4));
        }), false, true);
        tapestry = Lit("Tenture", Color.white, tapestryTex, null, 0.05f);

        var sky = Save("voute", Paint((u, v) =>
        {
            float x = Mathf.Repeat(u * 6 + (Mathf.FloorToInt(v * 6) % 2) * .5f, 1) - .5f, y = Mathf.Repeat(v * 6, 1) - .5f;
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            if (r < .07f + .08f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4)), 6)) return Palette.Gold;
            return Shade(Palette.Blue, .7f + .5f * Noise(u, v, 12));
        }));
        vault = Lit("VouteEtoilee", Color.white, sky, null, 0.1f, 0, Color.white * 0.18f, sky);

        var glow = Save("flamme", Paint((u, v) =>
        {
            float d = Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 2;
            float a = Mathf.Pow(Mathf.Clamp01(1 - d), 1.6f);
            return new Color(1, 1, 1, a);
        }), false, true);
        flame = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Flamme" };
        flame.SetTexture("_BaseMap", glow);
        flame.SetColor("_BaseColor", new Color(2.2f, 1.6f, 1f, 1));
        flame.SetFloat("_Surface", 1);
        flame.SetFloat("_Blend", 2);
        flame.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        flame.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        flame.SetFloat("_ZWrite", 0);
        flame.SetOverrideTag("RenderType", "Transparent");
        flame.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        flame.renderQueue = 3000;
        AssetDatabase.CreateAsset(flame, $"{Root}/Materials/Flamme.mat");

        fire = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "CoeurDeFlamme" };
        fire.SetColor("_BaseColor", new Color(3.2f, 1.35f, 0.25f, 1));
        AssetDatabase.CreateAsset(fire, $"{Root}/Materials/CoeurDeFlamme.mat");

        star = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Etoile" };
        star.SetColor("_BaseColor", new Color(1.5f, 1.55f, 1.8f, 1));
        AssetDatabase.CreateAsset(star, $"{Root}/Materials/Etoile.mat");
        moon = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Lune" };
        moon.SetColor("_BaseColor", new Color(1.5f, 1.55f, 1.65f, 1));
        AssetDatabase.CreateAsset(moon, $"{Root}/Materials/Lune.mat");
    }
}
