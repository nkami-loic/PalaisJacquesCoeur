using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Construit la scene "nuit de 1450" : cour, salle des festins, chapelle.
/// Menu : Palais > Construire la scene. Tout est regenere a chaque fois.
public static partial class PalaisBuilder
{
    const string Root = "Assets/Palais";
    const string ScenePath = "Assets/Scenes/Palais1450.unity";

    static Material stone, stoneDark, cobble, slate, wood, tiles, plaster, linen, gold, red, iron,
        glassWarm, stained, stainedShip, tapestry, banner, vault, flame, fire, star, moon, blue, arms, tympan;
    static Transform zone;

    [MenuItem("Palais/Construire la scene")]
    public static void Build()
    {
        AssetDatabase.DeleteAsset(Root);
        foreach (var d in new[] { Root, Root + "/Textures", Root + "/Materials", Root + "/Meshes" })
            Directory.CreateDirectory(d);
        AssetDatabase.Refresh();

        musicians.Clear(); torchSpots.Clear(); grabSpots.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildMaterials();

        BuildZone("Cour", Courtyard);
        BuildZone("SalleDesFestins", GreatHall);
        BuildZone("Chapelle", Chapel);
        BuildZone("Ciel", NightSky);
        Lighting();
        Visitor();
        Life();

        EditorSceneManager.SaveScene(scene, ScenePath);
        if (BakeLighting)
        {
            LastBake = BakeLights();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    public static string LastBake = "";

    static void BuildZone(string name, System.Action build)
    {
        zone = new GameObject(name).transform;
        build();
        Combine(zone);
    }

    // ---------------------------------------------------------------- Cour

    static void Courtyard()
    {
        Box("Sol", new Vector3(0, -0.25f, 0), new Vector3(18.6f, 0.5f, 22.6f), cobble, 2.5f);
        Box("TerreExterieure", new Vector3(0, -0.6f, 8), new Vector3(70, 0.4f, 70), stoneDark, 6f, false);

        Facade(new Vector3(0, 0, 11), 0, 18, 9, true);
        Facade(new Vector3(0, 0, -11), 180, 18, 8, false);
        Facade(new Vector3(9, 0, 0), 90, 22, 8.5f, false);
        Facade(new Vector3(-9, 0, 0), -90, 22, 8.5f, false);

        // Porte d'entree sur la rue (fermee)
        Box("Porte", new Vector3(0, 1.7f, -10.95f), new Vector3(2.6f, 3.4f, 0.12f), wood, 1.2f);
        PointedArch(new Vector3(0, 0, -10.85f), 1.5f, 3.1f, 0, stoneDark);
        PointedArch(new Vector3(0, 0, 10.9f), 1.5f, 3.1f, 0, stoneDark);
        PointedArch(new Vector3(0, 0, 10.75f), 1.85f, 3.3f, 0, gold, 0.09f);

        foreach (var (x, z, r, h) in stairTowers) StairTower(new Vector3(x, 0, z), r, h);
        BigTower(new Vector3(-14.5f, 0, -3), 3.6f, 18f);

        // Puits au centre-gauche
        Cylinder("Puits", new Vector3(-4, 0, -1), 0.9f, 0.9f, 8, stone);
        Cylinder("Eau", new Vector3(-4, 0.91f, -1), 0.7f, 0.02f, 8, slate, false);
        foreach (float dx in new[] { -0.85f, 0.85f })
            Box("Montant", new Vector3(-4 + dx, 1.6f, -1), new Vector3(0.12f, 2f, 0.12f), iron);
        Box("Traverse", new Vector3(-4, 2.65f, -1), new Vector3(1.9f, 0.12f, 0.12f), iron);

        // Flambeaux
        foreach (float x in new[] { -2.4f, 2.4f }) Torch(new Vector3(x, 2.5f, 10.75f), Vector3.back);
        foreach (float x in new[] { -2.4f, 2.4f }) Torch(new Vector3(x, 2.5f, -10.75f), Vector3.forward);
        // Sur la travee du milieu, qui n'a pas de fenetre au rez-de-chaussee (a z = -6, le flambeau tombait dans une fenetre).
        foreach (float z in new[] { -1.85f, 1.85f }) { Torch(new Vector3(8.75f, 2.5f, z), Vector3.left); Torch(new Vector3(-8.75f, 2.5f, z), Vector3.right); }

        // Bannieres aux armes (coeurs et coquilles)
        // Une seule banniere, au-dessus de la porte, entre les deux fenetres de l'etage : pendue a une tringle scellee au mur.
        // Son bas (6,2 m) reste au-dessus de la pointe de l'arc dore de la porte (5,2 m) : elle ne tombe plus dans l'arc.
        const float bannerTop = 8.3f, bannerH = 2.1f;
        Box("Banniere", new Vector3(0, bannerTop - bannerH / 2, 10.955f), new Vector3(1.2f, bannerH, 0.03f), banner, 0, false);
        Box("Tringle", new Vector3(0, bannerTop + 0.05f, 10.9f), new Vector3(1.5f, 0.05f, 0.05f), iron, 1f, false);
        foreach (float x in new[] { -0.62f, 0.62f })
            Box("Scellement", new Vector3(x, bannerTop + 0.05f, 10.94f), new Vector3(0.05f, 0.08f, 0.12f), iron, 1f, false);
        foreach (float x in new[] { -0.78f, 0.78f })
            Sphere("Pommeau", new Vector3(x, bannerTop + 0.05f, 10.9f), Vector3.one * 0.08f, gold);
    }

    /// Facade : face interieure dans le plan z=0 local, vers -z.
    static void Facade(Vector3 pos, float rotY, float length, float height, bool door)
    {
        var parent = new GameObject("Facade").transform;
        parent.SetParent(zone, false);
        parent.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        var previous = zone;
        zone = parent;

        if (door)
        {
            float side = (length - 2.8f) / 2f;
            Box("MurG", new Vector3(-(1.4f + side / 2), height / 2, 0.3f), new Vector3(side, height, 0.6f), stone, 2f);
            Box("MurD", new Vector3(1.4f + side / 2, height / 2, 0.3f), new Vector3(side, height, 0.6f), stone, 2f);
            Box("Linteau", new Vector3(0, (height + 3.9f) / 2, 0.3f), new Vector3(2.8f, height - 3.9f, 0.6f), stone, 2f);
            Box("Tympan", new Vector3(0, 4.05f, 0.45f), new Vector3(2.8f, 0.7f, 0.3f), stone, 2f);
        }
        else
            Box("Mur", new Vector3(0, height / 2, 0.3f), new Vector3(length, height, 0.6f), stone, 2f);

        if (door)
        {
            float side = (length - 2.8f) / 2f;
            foreach (float s in new[] { -1f, 1f })
                Box("Plinthe", new Vector3(s * (1.4f + side / 2), 0.25f, -0.06f), new Vector3(side, 0.5f, 0.12f), stoneDark, 2f, false);
        }
        else
            Box("Plinthe", new Vector3(0, 0.25f, -0.06f), new Vector3(length, 0.5f, 0.12f), stoneDark, 2f, false);
        foreach (float y in new[] { 4.45f, height - 0.15f })
        {
            if (door && y < 5f)
            {
                // Le cordon s'arrete de part et d'autre de l'arc de la porte (il ne le traverse pas).
                float gap = 1.95f, piece = length / 2 - gap;
                foreach (float s in new[] { -1f, 1f })
                {
                    Box("Corniche", new Vector3(s * (gap + piece / 2), y, -0.1f), new Vector3(piece, 0.18f, 0.2f), stoneDark, 2f, false);
                    Box("Filet", new Vector3(s * (gap + piece / 2), y - 0.16f, -0.05f), new Vector3(piece, 0.07f, 0.1f), stone, 1f, false);
                }
                continue;
            }
            Box("Corniche", new Vector3(0, y, -0.1f), new Vector3(length, 0.18f, 0.2f), stoneDark, 2f, false);
            Box("Filet", new Vector3(0, y - 0.16f, -0.05f), new Vector3(length, 0.07f, 0.1f), stone, 1f, false);
        }

        int bays = Mathf.FloorToInt(length / 3.6f);
        float step = length / bays;
        for (int i = 0; i < bays; i++)
        {
            float x = -length / 2 + step * (i + 0.5f);
            bool middle = Mathf.Abs(x) < 2.6f;
            // Pas de fenetre contre une tour d'escalier : elle y serait coupee en deux.
            bool againstTower = NearTower(parent.TransformPoint(new Vector3(x, 0, 0)));
            if (!middle && !againstTower) Window(new Vector3(x, 2.2f, 0), 1.2f, 1.8f);
            if (!(door && middle) && !againstTower) Window(new Vector3(x, 6.1f, 0), 1.3f, 2.0f);
            // Pilastres et pinacles
            float px = -length / 2 + step * i;
            if (i > 0 && !(door && Mathf.Abs(px) < 1.7f))
            {
                Box("Pilastre", new Vector3(px, height / 2, -0.09f), new Vector3(0.28f, height, 0.18f), stone, 2f, false);
                Cone("Pinacle", new Vector3(px, height, -0.05f), 0.22f, 1.1f, 4, stoneDark);
            }
            if (i % 2 == 0) Dormer(new Vector3(x, height, 0.1f));
        }
        Roof(new Vector3(0, height, 1.7f), length + 0.6f, 3.6f, 3.6f);
        zone = previous;
    }

    /// Tours d'escalier de la cour : position (x, z), rayon, hauteur.
    static readonly (float x, float z, float r, float h)[] stairTowers = { (-7.4f, 8.6f, 1.9f, 13.5f), (8.0f, 9.4f, 1.2f, 11f) };

    static bool NearTower(Vector3 p)
    {
        foreach (var t in stairTowers)
            if (new Vector2(p.x - t.x, p.z - t.z).magnitude < t.r + 1.4f) return true;
        return false;
    }

    static void Window(Vector3 c, float w, float h)
    {
        Box("Vitre", c + new Vector3(0, 0, -0.02f), new Vector3(w, h, 0.04f), glassWarm, 0.6f, false);
        Box("MeneauV", c + new Vector3(0, 0, -0.07f), new Vector3(0.09f, h, 0.08f), stoneDark, 1f, false);
        Box("MeneauH", c + new Vector3(0, h * 0.12f, -0.07f), new Vector3(w, 0.09f, 0.08f), stoneDark, 1f, false);
        // Armoiries de Jacques Coeur peintes dans les deux jours du haut (reconstitution).
        foreach (float s in new[] { -1f, 1f })
            Box("Armoiries", c + new Vector3(s * w / 4, h * 0.31f, -0.046f), new Vector3(w * 0.36f, w * 0.42f, 0.01f), arms, 0, false);
        foreach (float s in new[] { -1f, 1f })
            Box("Piedroit", c + new Vector3(s * (w / 2 + 0.08f), 0, -0.09f), new Vector3(0.16f, h + 0.2f, 0.18f), stone, 1f, false);
        Box("Appui", c + new Vector3(0, -h / 2 - 0.1f, -0.12f), new Vector3(w + 0.45f, 0.14f, 0.26f), stone, 1f, false);
        Box("Larmier", c + new Vector3(0, h / 2 + 0.14f, -0.12f), new Vector3(w + 0.45f, 0.12f, 0.24f), stone, 1f, false);
    }

    /// Lucarne a gable flamboyant avec blason porte par un ange.
    static void Dormer(Vector3 basePos)
    {
        Box("Lucarne", basePos + new Vector3(0, 0.75f, 0.35f), new Vector3(1.3f, 1.5f, 0.6f), stone, 1.5f, false);
        Box("LucarneVitre", basePos + new Vector3(0, 0.75f, 0.03f), new Vector3(0.7f, 0.95f, 0.04f), glassWarm, 0.6f, false);
        Prism("Gable", basePos + new Vector3(0, 1.5f, 0.3f), 1.5f, 0.5f, 1.3f, stone);
        Cone("Fleuron", basePos + new Vector3(0, 2.75f, 0.3f), 0.09f, 0.55f, 6, gold);
        Sphere("Blason", basePos + new Vector3(0, 1.95f, 0.02f), new Vector3(0.3f, 0.36f, 0.08f), gold);
        foreach (float s in new[] { -1f, 1f })
            Cone("Pinacle", basePos + new Vector3(s * 0.72f, 1.5f, 0.1f), 0.12f, 0.9f, 4, stoneDark);
    }

    static void StairTower(Vector3 p, float r, float h)
    {
        Cylinder("Tour", p, r, h, 8, stone);
        foreach (float y in new[] { 4.3f, 8.6f, h - 0.25f })
            Cylinder("Bandeau", p + Vector3.up * y, r + 0.14f, 0.22f, 8, stoneDark, false);
        Cone("Toit", p + Vector3.up * h, r + 0.35f, r * 2.6f, 8, slate);
        Cone("Epi", p + Vector3.up * (h + r * 2.45f), 0.08f, 1.2f, 6, gold);
        var toCentre = new Vector3(-p.x, 0, -p.z).normalized;
        float yaw = Mathf.Atan2(toCentre.x, toCentre.z) * Mathf.Rad2Deg;
        float face = Mathf.Round((yaw - 22.5f) / 45f) * 45f + 22.5f;
        var dir = Quaternion.Euler(0, face, 0) * Vector3.forward;
        for (int i = 0; i < 3; i++)
        {
            var c = p + dir * (r * 0.925f + 0.02f) + Vector3.up * (2.4f + i * 3.1f);
            Box("Baie", c, new Vector3(r * 0.45f, 1.1f, 0.05f), glassWarm, 0.6f, false, face);
        }
    }

    static void BigTower(Vector3 p, float r, float h)
    {
        Cylinder("TourDeLaChaussee", p, r, h, 14, stoneDark);
        Cylinder("Couronne", p + Vector3.up * h, r + 0.35f, 0.5f, 14, stone, false);
        for (int i = 0; i < 14; i++)
        {
            var d = Quaternion.Euler(0, i * 360f / 14f, 0) * Vector3.forward;
            Box("Creneau", p + d * (r + 0.2f) + Vector3.up * (h + 0.85f), new Vector3(0.7f, 0.7f, 0.3f), stone, 1f, false, i * 360f / 14f);
        }
        Cone("Toit", p + Vector3.up * (h + 0.5f), r - 0.2f, 5.5f, 14, slate);
    }

    // ---------------------------------------------------------------- Salle des festins

    static void GreatHall()
    {
        const float z0 = 11.6f, z1 = 27.6f, w = 6f, h = 6.5f;
        float mid = (z0 + z1) / 2, len = z1 - z0;
        Box("Dallage", new Vector3(0, -0.23f, mid - 0.3f), new Vector3(12.4f, 0.5f, len + 0.6f), tiles, 1.6f);
        Box("MurOuest", new Vector3(-w - 0.3f, h / 2, mid), new Vector3(0.6f, h, len), plaster, 2.5f);
        Box("MurNord", new Vector3(0, h / 2, z1 + 0.3f), new Vector3(13.2f, h, 0.6f), plaster, 2.5f);
        // Mur est avec la porte de la chapelle (z = 19.6 a 21.6)
        Box("MurEstA", new Vector3(w + 0.3f, h / 2, (z0 + 19.6f) / 2), new Vector3(0.6f, h, 19.6f - z0), plaster, 2.5f);
        Box("MurEstB", new Vector3(w + 0.3f, h / 2, (21.6f + z1) / 2), new Vector3(0.6f, h, z1 - 21.6f), plaster, 2.5f);
        Box("Imposte", new Vector3(w + 0.3f, (h + 3.2f) / 2, 20.6f), new Vector3(0.6f, h - 3.2f, 2f), plaster, 2.5f);
        PointedArch(new Vector3(w - 0.02f, 0, 20.6f), 1.05f, 2.3f, 90, stone);
        // Seuil de pierre dans l'epaisseur du mur : sans lui, un trou entre le dallage et le sol de la chapelle.
        Box("Seuil", new Vector3(w + 0.3f, -0.23f, 20.6f), new Vector3(0.66f, 0.5f, 2.1f), stone, 1f);

        Box("Plafond", new Vector3(0, h + 0.15f, mid), new Vector3(12.6f, 0.3f, len), wood, 1.5f, false);
        for (float z = z0 + 0.8f; z < z1; z += 1.6f)
            Box("Poutre", new Vector3(0, h - 0.14f, z), new Vector3(12, 0.28f, 0.24f), wood, 1f, false);
        foreach (float x in new[] { -3f, 0f, 3f })
            Box("Sommier", new Vector3(x, h - 0.36f, mid), new Vector3(0.3f, 0.18f, len), wood, 1f, false);
        foreach (var (x, a, b) in new[] { (-w + 0.03f, z0, 17.35f), (-w + 0.03f, 21.85f, z1), (w - 0.03f, 21.6f, z1) })
            Box("Lambris", new Vector3(x, 0.55f, (a + b) / 2), new Vector3(0.06f, 1.1f, b - a), wood, 1f, false);

        Fireplace(new Vector3(-w, 0, 19.6f));
        MusicianGallery(z0);
        Banquet();

        foreach (float x in new[] { -3.2f, 3.2f }) Box("Tenture", new Vector3(x, 3.2f, z1 - 0.04f), new Vector3(2.6f, 3.6f, 0.05f), tapestry, 0, false);
        Box("Banniere", new Vector3(0, 4.3f, z1 - 0.05f), new Vector3(1.5f, 2.8f, 0.05f), banner, 0, false);
        foreach (float z in new[] { 15f, 24.5f }) Box("Tenture", new Vector3(w - 0.04f, 3.2f, z), new Vector3(0.05f, 3.6f, 3f), tapestry, 0, false);
        foreach (float z in new[] { 14.5f, 24.8f }) Torch(new Vector3(-w + 0.25f, 2.6f, z), Vector3.right);
        foreach (float z in new[] { 17.5f, 23f }) Torch(new Vector3(w - 0.25f, 2.6f, z), Vector3.left);
    }

    /// Cheminee monumentale sculptee en chateau fort.
    static void Fireplace(Vector3 p)
    {
        foreach (float s in new[] { -1f, 1f })
        {
            Box("Piedroit", p + new Vector3(0.55f, 1.15f, s * 2.0f), new Vector3(1.1f, 2.3f, 0.5f), stone, 1f);
            Cylinder("Colonnette", p + new Vector3(1.12f, 0, s * 2.0f), 0.14f, 2.3f, 8, stone, false);
        }
        Box("Atre", p + new Vector3(0.6f, 0.06f, 0), new Vector3(1.2f, 0.12f, 3.5f), stoneDark, 1f);
        Box("FondNoir", p + new Vector3(0.03f, 1.2f, 0), new Vector3(0.06f, 2.3f, 3.5f), iron, 1f, false);
        Box("Manteau", p + new Vector3(0.62f, 2.55f, 0), new Vector3(1.25f, 0.55f, 4.7f), stone, 1f);
        Box("Frise", p + new Vector3(1.26f, 2.55f, 0), new Vector3(0.04f, 0.12f, 4.6f), gold, 1f, false);
        Box("Hotte", p + new Vector3(0.4f, 4.4f, 0), new Vector3(0.8f, 3.2f, 4.2f), stone, 1f);
        // Courtine crenelee, tours, fenetres et guetteurs
        Box("Chemin", p + new Vector3(0.95f, 3.0f, 0), new Vector3(0.4f, 0.35f, 4.3f), stone, 0.5f, false);
        for (float z = -2f; z <= 2.01f; z += 0.4f)
            Box("Merlon", p + new Vector3(1.1f, 3.29f, z), new Vector3(0.12f, 0.24f, 0.2f), stone, 0.5f, false);
        foreach (float z in new[] { -1.9f, -0.65f, 0.65f, 1.9f })
        {
            Cylinder("Tourelle", p + new Vector3(0.95f, 3.1f, z), 0.24f, 1.0f, 10, stone, false);
            Cone("Poivriere", p + new Vector3(0.95f, 4.1f, z), 0.33f, 0.6f, 10, slate);
            Box("Meurtriere", p + new Vector3(1.19f, 3.7f, z), new Vector3(0.02f, 0.3f, 0.09f), glassWarm, 0.3f, false);
        }
        foreach (float z in new[] { -1.3f, 0f, 1.3f })
        {
            Box("Lucarne", p + new Vector3(0.82f, 3.75f, z), new Vector3(0.04f, 0.6f, 0.45f), glassWarm, 0.4f, false);
            Sphere("Guetteur", p + new Vector3(1.0f, 3.52f, z + 0.3f), new Vector3(0.12f, 0.12f, 0.12f), stoneDark);
            Cylinder("Buste", p + new Vector3(1.0f, 3.2f, z + 0.3f), 0.08f, 0.28f, 8, red, false);
        }
        Box("Ecu", p + new Vector3(0.83f, 4.9f, 0), new Vector3(0.06f, 1.1f, 0.9f), banner, 0, false);
        // Buches pleines (bouts fermes), couchees dans le sens de l'atre : trois dessous, deux dessus.
        var logs = new (float x, float y, float z, float yaw, float len)[]
        {
            (0.35f, 0.21f, -0.05f, 6f, 1.0f), (0.6f, 0.21f, 0.08f, -8f, 1.05f), (0.85f, 0.21f, -0.1f, 4f, 0.9f),
            (0.48f, 0.39f, 0.15f, -14f, 0.85f), (0.73f, 0.39f, -0.12f, 12f, 0.8f),
        };
        foreach (var l in logs)
        {
            var log = Spawn("Buche", Log(0.095f, l.len, 10), Vector3.zero, wood, false);
            var rot = Quaternion.Euler(0, l.yaw, 0) * Quaternion.Euler(90, 0, 0);
            log.transform.rotation = rot;
            log.transform.position = p + new Vector3(l.x, l.y, l.z) - rot * Vector3.up * (l.len / 2);
        }
        Flames(p + new Vector3(0.6f, 0.25f, 0), new Vector3(0.6f, 0.05f, 2.2f), 0.6f, 140);
        for (int i = 0; i < 9; i++)
            Tongue(p + new Vector3(0.55f + (i % 2) * 0.2f, 0.22f, -1.1f + i * 0.275f), 0.3f + 0.22f * (i * 5 % 4) / 3f);
        Lamp(p + new Vector3(1.5f, 1.2f, 0), Palette.Flame, 14f, 11f, 0.3f);
        hearth = p + new Vector3(0.8f, 0.6f, 0);
    }

    static void MusicianGallery(float z0)
    {
        Box("Tribune", new Vector3(0, 4.35f, z0 + 0.8f), new Vector3(6, 0.2f, 1.6f), wood, 1f);
        Box("Lisse", new Vector3(0, 5.35f, z0 + 1.55f), new Vector3(6, 0.12f, 0.14f), wood, 1f, false);
        for (float x = -2.9f; x <= 2.91f; x += 0.3625f)
            Box("Balustre", new Vector3(x, 4.9f, z0 + 1.55f), new Vector3(0.09f, 0.85f, 0.09f), wood, 1f, false);
        foreach (float x in new[] { -2.7f, 2.7f })
            Box("Console", new Vector3(x, 3.95f, z0 + 0.45f), new Vector3(0.3f, 0.6f, 0.9f), stone, 1f, false);
        foreach (float x in new[] { -1.6f, 0f, 1.6f }) musicians.Add((new Vector3(x, 4.45f, z0 + 0.8f), x == 0 ? red : slate));
    }

    static void Figure(Vector3 p, Material robe)
    {
        Cone("Robe", p, 0.34f, 1.35f, 10, robe);
        Sphere("Tete", p + Vector3.up * 1.32f, Vector3.one * 0.26f, linen);
        Sphere("Coiffe", p + Vector3.up * 1.43f, new Vector3(0.3f, 0.14f, 0.3f), robe);
        Sphere("Luth", p + new Vector3(0.1f, 0.85f, 0.26f), new Vector3(0.24f, 0.32f, 0.12f), gold);
    }

    static void Banquet()
    {
        const float x = 1.2f;
        Box("Nappe", new Vector3(x, 0.87f, 19.6f), new Vector3(1.5f, 0.06f, 9f), linen, 1f);
        Box("Retombee", new Vector3(x, 0.68f, 19.6f), new Vector3(1.52f, 0.32f, 9.02f), red, 1f, false);
        for (float z = 15.6f; z <= 23.7f; z += 2f)
            Box("Treteau", new Vector3(x, 0.42f, z), new Vector3(1.1f, 0.84f, 0.14f), wood, 1f, false);
        foreach (float s in new[] { -1.25f, 1.25f })
        {
            Box("Banc", new Vector3(x + s, 0.45f, 19.6f), new Vector3(0.4f, 0.1f, 8.6f), wood, 1f);
            for (float z = 15.8f; z <= 23.5f; z += 1.9f)
                Box("Pied", new Vector3(x + s, 0.2f, z), new Vector3(0.34f, 0.4f, 0.1f), wood, 1f, false);
        }
        for (float z = 15.6f; z <= 23.6f; z += 1f)
            foreach (float s in new[] { -0.45f, 0.45f })
            {
                Cylinder("Assiette", new Vector3(x + s, 0.9f, z), 0.16f, 0.02f, 12, gold, false);
                if (z < 17.7f) grabSpots.Add(new Vector3(x + s * 0.55f, 0.93f, z + 0.25f));
                else Cylinder("Gobelet", new Vector3(x + s * 0.55f, 0.9f, z + 0.25f), 0.05f, 0.17f, 8, gold, false);
            }
        for (float z = 16.6f; z <= 22.7f; z += 3f)
        {
            Cylinder("Pied", new Vector3(x, 0.9f, z), 0.04f, 0.5f, 8, gold, false);
            Box("Bras", new Vector3(x, 1.36f, z), new Vector3(0.05f, 0.04f, 0.56f), gold, 1f, false);
            foreach (float d in new[] { -0.26f, 0f, 0.26f }) Candle(new Vector3(x, 1.38f, z + d));
            Lamp(new Vector3(x, 1.9f, z), Palette.Flame, 2.4f, 4.5f, 0.15f);
        }
        for (float z = 17.6f; z <= 21.7f; z += 2f)
        {
            Sphere("Pain", new Vector3(x, 0.98f, z), new Vector3(0.3f, 0.16f, 0.24f), wood);
            // Plats attestes au XVe s. (le melon n'arrive en France que vers 1495 : pas sur cette table).
            Dish(new Vector3(x, 0.9f, z + 0.5f), (int)z % 3);
        }
    }

    // ---------------------------------------------------------------- Chapelle

    static void Chapel()
    {
        const float x0 = 6.6f, x1 = 12.6f, z0 = 17f, z1 = 27f, spring = 4f;
        float cx = (x0 + x1) / 2, mid = (z0 + z1) / 2;
        Box("Sol", new Vector3(cx + 0.15f, -0.22f, mid), new Vector3(6.3f, 0.5f, 10), tiles, 1f);
        Box("MurEst", new Vector3(x1 + 0.3f, spring / 2, mid), new Vector3(0.6f, spring, 10), stone, 2f);
        Box("MurSud", new Vector3(cx, 3.6f, z0 - 0.3f), new Vector3(7.2f, 7.2f, 0.6f), stone, 2f);
        Box("MurNord", new Vector3(cx, 3.6f, z1 + 0.3f), new Vector3(7.2f, 7.2f, 0.6f), stone, 2f);
        Vault(new Vector3(cx, spring, mid), 3f, 10f);

        for (float z = z0 + 0.1f; z <= z1; z += 2.45f)
        {
            Rib(new Vector3(cx, spring, z), 2.95f);
            foreach (float x in new[] { x0 + 0.12f, x1 - 0.12f })
            {
                Cylinder("Colonne", new Vector3(x, 0, z), 0.11f, spring, 8, stone, false);
                Angel(new Vector3(x + (x < cx ? 0.14f : -0.14f), spring - 0.5f, z), x < cx ? 90 : -90);
            }
        }
        // Vitraux lateraux : l'arc brise (haut = appui + hauteur + 0,58 x 1,73) reste sous la naissance de la voute (4 m).
        foreach (float z in new[] { 18.6f, 23.5f })
            StainedWindow(new Vector3(x1 - 0.02f, 1.95f, z), 90, 1.0f, 1.9f, stained);
        // Vitrail du chevet : l'arc culmine a 6,2 m, sous la cle de voute (7 m).
        StainedWindow(new Vector3(cx, 3.0f, z1 - 0.02f), 0, 2.0f, 2.6f, stained);
        Box("Tympan", new Vector3(cx, 4.95f, z1 - 0.055f), new Vector3(1.3f, 0.95f, 0.01f), tympan, 0, false); // fleur de lys accostee de deux coeurs (attestee) // le vitrail au navire est dans la chambre des Galées, pas dans la chapelle

        Box("Marche", new Vector3(cx, 0.1f, z1 - 1.4f), new Vector3(4, 0.2f, 2.6f), stone, 1f);
        Box("Autel", new Vector3(cx, 0.7f, z1 - 0.8f), new Vector3(2.2f, 1f, 0.8f), stone, 1f);
        Box("NappeAutel", new Vector3(cx, 1.22f, z1 - 0.8f), new Vector3(2.35f, 0.05f, 0.9f), linen, 1f, false);
        // Croix d'autel posee sur son socle a degres, lui-meme pose sur la nappe (dessus a 1,245 m).
        Box("SocleCroix", new Vector3(cx, 1.275f, z1 - 0.6f), new Vector3(0.34f, 0.06f, 0.22f), gold, 1f, false);
        Box("SocleCroix2", new Vector3(cx, 1.335f, z1 - 0.6f), new Vector3(0.22f, 0.06f, 0.15f), gold, 1f, false);
        Box("Croix", new Vector3(cx, 1.81f, z1 - 0.6f), new Vector3(0.08f, 0.9f, 0.08f), gold, 1f, false);
        Box("Traverse", new Vector3(cx, 1.98f, z1 - 0.6f), new Vector3(0.5f, 0.08f, 0.08f), gold, 1f, false);
        foreach (float dx in new[] { -0.9f, -0.6f, 0.6f, 0.9f })
        {
            Cylinder("Chandelier", new Vector3(cx + dx, 1.24f, z1 - 0.8f), 0.04f, 0.3f, 8, gold, false);
            Candle(new Vector3(cx + dx, 1.54f, z1 - 0.8f));
        }
        Lamp(new Vector3(cx, 2.2f, z1 - 1.7f), Palette.Flame, 4f, 7f, 0.12f);
        Lamp(new Vector3(cx + 1.6f, 3f, 21f), Palette.Hex("#6F8BFF"), 3f, 7f, 0.03f);
        Lamp(new Vector3(cx - 1f, 3.2f, 18.6f), Palette.Flame, 3f, 7f, 0.08f);
    }

    static void StainedWindow(Vector3 c, float yaw, float w, float h, Material m)
    {
        var q = Quaternion.Euler(0, yaw, 0);
        Box("Vitrail", c, new Vector3(w, h, 0.05f), m, 0, false, yaw);
        foreach (float s in new[] { -1f, 1f })
            Box("Piedroit", c + q * new Vector3(s * (w / 2 + 0.08f), 0, -0.05f), new Vector3(0.16f, h, 0.16f), stoneDark, 1f, false, yaw);
        Box("Appui", c + q * new Vector3(0, -h / 2 - 0.08f, -0.07f), new Vector3(w + 0.4f, 0.16f, 0.2f), stoneDark, 1f, false, yaw);
        PointedArch(c + q * new Vector3(0, -h / 2, -0.06f), w / 2 + 0.08f, h, yaw, stoneDark, 0.14f);
    }

    static void Angel(Vector3 p, float yaw)
    {
        var q = Quaternion.Euler(0, yaw, 0);
        Cone("AngeRobe", p, 0.13f, 0.42f, 8, gold);
        Sphere("AngeTete", p + Vector3.up * 0.44f, Vector3.one * 0.13f, linen);
        foreach (float s in new[] { -1f, 1f })
        {
            var wing = Sphere("Aile", p + q * new Vector3(s * 0.18f, 0.36f, -0.04f), new Vector3(0.28f, 0.11f, 0.03f), gold);
            wing.transform.rotation = q * Quaternion.Euler(0, 0, s * 38f);
        }
    }

    // ---------------------------------------------------------------- Ciel et lumiere

    static void NightSky()
    {
        var rng = new System.Random(1450);
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        for (int i = 0; i < 900; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2;
            float y = Mathf.Lerp(0.06f, 1f, (float)rng.NextDouble());
            float r = Mathf.Sqrt(1 - y * y);
            var d = new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
            var c = d * 90f;
            float s = Mathf.Lerp(0.07f, 0.24f, Mathf.Pow((float)rng.NextDouble(), 3));
            var right = Vector3.Cross(d, Vector3.forward).normalized * s;
            var up = Vector3.Cross(right, d).normalized * s;
            int n = verts.Count;
            verts.AddRange(new[] { c - right, c + up, c + right, c - up });
            uvs.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
            tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n + 2, n + 1, n, n + 3, n + 2, n });
        }
        var mesh = new Mesh { name = "Etoiles" };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        Spawn("Etoiles", mesh, Vector3.zero, star, false);
        // La lune est posee a part (Lighting), dans l'axe de la lumiere de lune.
    }

    static void Lighting()
    {
        var sun = new GameObject("ClairDeLune").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Palette.Moon;
        sun.intensity = 0.9f;
        sun.shadows = LightShadows.Soft;
        sun.lightmapBakeType = LightmapBakeType.Baked; // ombres de lune precalculees : aucun cout sur le Quest
        sun.shadowAngle = 1.5f;
        sun.transform.rotation = Quaternion.Euler(48, 212, 0);
        RenderSettings.sun = sun;
        Moon(-sun.transform.forward);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#3A4C84");
        RenderSettings.ambientEquatorColor = Palette.Hex("#3A3444");
        RenderSettings.ambientGroundColor = Palette.Hex("#1C1410");
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Palette.Sky;
        RenderSettings.fogDensity = 0.0065f;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Root + "/Nuit1450_Volume.asset");
        var tone = profile.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES;
        var bloom = profile.Add<Bloom>(true); bloom.intensity.value = 0.25f; bloom.threshold.value = 0.9f; bloom.scatter.value = 0.65f;
        var vig = profile.Add<Vignette>(true); vig.intensity.value = 0.2f;
        var col = profile.Add<ColorAdjustments>(true); col.saturation.value = 8; col.contrast.value = 8; col.postExposure.value = 0.2f;
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        var vol = new GameObject("PostTraitement").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1;
        vol.sharedProfile = profile;

        // Forward+ : toutes les flammes eclairent sans limite de lumieres par objet.
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
            data.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(data);
        }
    }

    // ---------------------------------------------------------------- Feux

    static void Torch(Vector3 p, Vector3 outward)
    {
        // Porte-torche en fer forge, fixe au mur : rosace scellee, bras rond, console en diagonale,
        // anneau qui tient un manche de bois effile, coupelle evasee ou brule la poix.
        var wall = p - outward * 0.25f;
        var tip = wall + outward * 0.3f;
        var side = Vector3.one - Abs(outward);
        const float armY = -0.27f;
        Sphere("Rosace", wall + Vector3.up * armY, side * 0.12f + Abs(outward) * 0.035f, iron);
        Sphere("Rosace", wall + Vector3.up * (armY - 0.24f), side * 0.08f + Abs(outward) * 0.03f, iron);
        Rod("Bras", wall + Vector3.up * armY, tip + Vector3.up * armY, 0.016f);
        Rod("Console", wall + Vector3.up * (armY - 0.24f), wall + outward * 0.2f + Vector3.up * armY, 0.012f);
        Spawn("Anneau", Frustum(0.052f, 0.052f, 0.03f, 14), tip + Vector3.up * (armY - 0.015f), iron, false);
        Spawn("Manche", Frustum(0.028f, 0.04f, 0.47f, 12), tip + Vector3.down * 0.45f, wood, false);
        Sphere("Talon", tip + Vector3.down * 0.45f, new Vector3(0.056f, 0.035f, 0.056f), wood);
        Spawn("Coupe", Frustum(0.045f, 0.085f, 0.11f, 14), tip + Vector3.down * 0.02f, iron, false);
        Spawn("Rebord", Frustum(0.09f, 0.09f, 0.015f, 14), tip + Vector3.up * 0.085f, iron, false);
        Tongue(tip + Vector3.up * 0.05f, 0.2f);
        Flames(tip + Vector3.up * 0.16f, new Vector3(0.08f, 0.02f, 0.08f), 0.38f, 40);
        Lamp(tip + outward * 0.3f + Vector3.up * 0.3f, Palette.Flame, 4.5f, 9f, 0.25f);
        torchSpots.Add(tip + Vector3.up * 0.2f);
    }

    /// Tige de fer ronde entre deux points.
    static void Rod(string name, Vector3 from, Vector3 to, float r)
    {
        var d = to - from;
        Spawn(name, Frustum(r, r, d.magnitude, 8), from, iron, false).transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
    }

    static Material roast, crust, pear, grape;

    /// Un plat dore pose sur la nappe : 0 = volaille rotie, 1 = pate en croute, 2 = coupe de fruits.
    static void Dish(Vector3 p, int kind)
    {
        if (roast == null) roast = Lit("Roti", Palette.Hex("#8E4A22"), null, null, 0.55f);
        if (crust == null) crust = Lit("Croute", Palette.Hex("#C98A3E"), null, null, 0.35f);
        if (pear == null) pear = Lit("Poire", Palette.Hex("#B3A545"), null, null, 0.3f);
        if (grape == null) grape = Lit("Raisin", Palette.Hex("#4B2350"), null, null, 0.5f);
        Cylinder("Plat", p, 0.22f, 0.02f, 16, gold, false);
        var top = p + Vector3.up * 0.02f;
        switch (kind)
        {
            case 0: // chapon roti, cuisses relevees, sur un lit de pain
                Sphere("Tranchoir", top + Vector3.up * 0.015f, new Vector3(0.3f, 0.03f, 0.22f), linen);
                Sphere("Volaille", top + Vector3.up * 0.09f, new Vector3(0.24f, 0.14f, 0.17f), roast);
                Sphere("Poitrine", top + new Vector3(0.05f, 0.12f, 0), new Vector3(0.13f, 0.09f, 0.13f), roast);
                foreach (float s in new[] { -1f, 1f })
                {
                    var leg = Sphere("Cuisse", top + new Vector3(-0.07f, 0.1f, s * 0.08f), new Vector3(0.07f, 0.07f, 0.12f), roast);
                    leg.transform.rotation = Quaternion.Euler(0, s * 30f, -35f);
                    Sphere("Manchon", top + new Vector3(-0.13f, 0.14f, s * 0.1f), Vector3.one * 0.025f, linen);
                }
                break;
            case 1: // pate en croute, couvercle dore et cheminee
                Cylinder("Pate", top, 0.13f, 0.1f, 14, crust, false);
                Cylinder("Couvercle", top + Vector3.up * 0.1f, 0.14f, 0.02f, 14, crust, false);
                Sphere("Dome", top + Vector3.up * 0.12f, new Vector3(0.24f, 0.06f, 0.24f), crust);
                Cylinder("Cheminee", top + Vector3.up * 0.14f, 0.02f, 0.03f, 8, roast, false);
                break;
            default: // coupe de pommes, poires et raisins
                Cylinder("Pied", top, 0.04f, 0.08f, 10, gold, false);
                Spawn("Coupe", Frustum(0.07f, 0.17f, 0.06f, 16), top + Vector3.up * 0.08f, gold, false);
                var c = top + Vector3.up * 0.15f;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    Sphere(i % 2 == 0 ? "Pomme" : "Poire", c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.08f,
                        i % 2 == 0 ? Vector3.one * 0.07f : new Vector3(0.06f, 0.08f, 0.06f), i % 2 == 0 ? red : pear);
                }
                for (int i = 0; i < 9; i++)
                    Sphere("Raisin", c + new Vector3(0.02f * (i % 3 - 1), 0.05f - 0.018f * (i / 3), 0.02f * ((i + 1) % 3 - 1)), Vector3.one * 0.028f, grape);
                break;
        }
    }

    /// Melons sur la table (Asset Store : Simple Fruits Package LITE, R&M Studios), si le pack est importe :
    /// un demi-melon et deux tranches par plat. Echelle reduite (melon brode de l'epoque, ~15 cm).
    static bool Melon(Vector3 p, float seed)
    {
        const string dir = "Assets/R&M Studios/Simple Fruits Package- LITE (Stylized, Hand-painted, 3D) #2/Prefab/";
        var half = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "melonHalved.prefab");
        var slice = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "melonSliced.prefab");
        if (half == null || slice == null) return false;
        Cylinder("Plat", p, 0.2f, 0.02f, 14, gold, false);
        Place(half, p + Vector3.up * 0.02f, Quaternion.Euler(0, seed * 37f, 0), 0.55f);
        Place(slice, p + new Vector3(0.13f, 0.02f, 0.06f), Quaternion.Euler(0, seed * 53f + 40f, 0), 0.55f);
        Place(slice, p + new Vector3(-0.12f, 0.02f, -0.08f), Quaternion.Euler(0, seed * 71f - 30f, 0), 0.55f);
        return true;
    }

    static void Place(GameObject prefab, Vector3 pos, Quaternion rot, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zone);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = Vector3.one * scale;
        // pose le fond de l'objet sur le plat
        var b = new Bounds(pos, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { b = r.bounds; break; }
        foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        go.transform.position += Vector3.up * (pos.y - b.min.y);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
    }

    static void Candle(Vector3 p)
    {
        Cylinder("Cierge", p, 0.022f, 0.16f, 6, linen, false);
        Tongue(p + Vector3.up * 0.16f, 0.06f);
    }

    /// Coeur de flamme : goutte lumineuse que le bloom fait rayonner.
    static void Tongue(Vector3 basePos, float height)
    {
        float r = height * 0.24f;
        Sphere("Braise", basePos + Vector3.up * r, new Vector3(r * 2, r * 2, r * 2), fire);
        Cone("Langue", basePos + Vector3.up * r * 1.3f, r * 0.9f, height - r, 7, fire);
    }

    /// Part de la lumiere d'une flamme laissee en temps reel (le vacillement) ; le reste est precalcule.
    const float LiveShare = 0.35f;

    /// Une flamme = une lumiere precalculee (lumiere de base, rebonds, ombres douces, gratuite sur le Quest)
    /// + une petite lumiere temps reel qui vacille (meme amplitude de vacillement qu'avant).
    static void Lamp(Vector3 p, Color color, float intensity, float range, float flicker)
    {
        var baked = new GameObject("LumiereCuite").AddComponent<Light>();
        baked.transform.SetParent(zone, false);
        baked.transform.position = p;
        baked.type = LightType.Point;
        baked.color = color;
        baked.intensity = intensity * (1f - LiveShare);
        baked.range = range;
        baked.lightmapBakeType = LightmapBakeType.Baked;
        baked.shadows = LightShadows.Soft;
        baked.shadowRadius = 0.15f;

        var l = new GameObject("Lumiere").AddComponent<Light>();
        l.transform.SetParent(zone, false);
        l.transform.position = p;
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity * LiveShare;
        l.range = range;
        l.lightmapBakeType = LightmapBakeType.Realtime;
        l.shadows = LightShadows.None;
        var f = new SerializedObject(l.gameObject.AddComponent<TorchFlicker>());
        f.FindProperty("amount").floatValue = Mathf.Min(1f, flicker / LiveShare);
        f.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Flames(Vector3 p, Vector3 area, float size, float rate)
    {
        var go = new GameObject("Flammes");
        go.transform.SetParent(zone, false);
        go.transform.position = p;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(Palette.Flame, Palette.Gold);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.CeilToInt(rate);
        main.prewarm = true;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
        vel.y = new ParticleSystem.MinMaxCurve(size * 0.8f, size * 1.8f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
        var over = ps.sizeOverLifetime;
        over.enabled = true;
        over.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0.15f));
        var colors = ps.colorOverLifetime;
        colors.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Palette.Flame, 0.5f), new GradientColorKey(Palette.Red, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0, 1) });
        colors.color = g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = flame;
        Halo(go.transform, Mathf.Min(size * 4.5f, 1.8f));
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
}
