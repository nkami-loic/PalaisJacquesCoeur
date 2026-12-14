using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

/// Ce qui fait vivre la visite : voix et sous-titres, musique, sons, musiciens animes,
/// objets a saisir, final dans la chapelle, confort VR.
public static partial class PalaisBuilder
{
    const string AudioRoot = "Assets/Audio";
    static readonly List<(Vector3 pos, Material robe)> musicians = new();
    static readonly List<Vector3> torchSpots = new();
    static readonly List<Vector3> grabSpots = new();
    static Vector3 hearth;

    [System.Serializable] class NarrationLine { public string id, zone, text; }
    [System.Serializable] class Narration { public NarrationLine[] l; }

    static void Life()
    {
        ImportAudio();
        var life = new GameObject("Vie").transform;
        var rig = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var cam = rig.Camera;

        Musicians(life);
        Grabbables(life);

        var music = Source("Musique", new Vector3(0, 5.2f, 12.4f), Clip("Ambiance/musique"), 0.55f, 0.85f, 3, 35, life);
        music.priority = 32;
        Source("FeuCheminee", hearth, Clip("Ambiance/feu_cheminee"), 0.8f, 1, 1.2f, 12, life);
        var torch = Clip("Ambiance/flambeau");
        foreach (var p in torchSpots) Source("Flambeau", p, torch, 0.28f, 1, 0.4f, 4.5f, life).time = Random.value * 5;

        // Final de la chapelle : vitraux, voute, lumiere doree, cloches.
        var finaleGo = new GameObject("FinaleChapelle");
        finaleGo.transform.SetParent(life);
        var finale = finaleGo.AddComponent<FinaleGlow>();
        var chapel = GameObject.Find("Chapelle").transform;
        finale.glowing = chapel.GetComponentsInChildren<MeshRenderer>()
            .Where(r => r.sharedMaterial == stainedShip || r.sharedMaterial == stained || r.sharedMaterial == vault).ToArray();
        var glowLights = new List<Light>();
        foreach (var p in new[] { new Vector3(9.6f, 4.6f, 24.5f), new Vector3(9.6f, 4.4f, 19.5f) })
        {
            var l = new GameObject("LumiereFinale").AddComponent<Light>();
            l.transform.SetParent(finaleGo.transform);
            l.transform.position = p;
            l.type = LightType.Point;
            l.color = Palette.Gold;
            l.intensity = 2.5f;
            l.range = 9;
            glowLights.Add(l);
        }
        finale.lights = glowLights.ToArray();
        finale.bells = Source("Cloches", new Vector3(9.6f, 6, 25), Clip("Ambiance/cloches"), 1f, 0.7f, 5, 70, finaleGo.transform, false);

        // Guide : voix de Jacques Coeur et sous-titres.
        var guideGo = new GameObject("GuideJacquesCoeur");
        guideGo.transform.SetParent(life);
        var guide = guideGo.AddComponent<VisitGuide>();
        guide.head = cam.transform;
        guide.voice = Source("Voix", Vector3.zero, null, 1f, 0, 1, 10, guideGo.transform, false);
        guide.voice.priority = 0;
        guide.wind = Source("Vent", Vector3.zero, Clip("Ambiance/vent"), 0.35f, 0, 1, 10, guideGo.transform);
        guide.finale = finale;
        guide.zones = new[]
        {
            new VisitGuide.Zone { name = "Cour", bounds = new Bounds(new Vector3(0, 2, 0), new Vector3(18, 6, 22)) },
            new VisitGuide.Zone { name = "SalleDesFestins", bounds = new Bounds(new Vector3(0, 3, 19.6f), new Vector3(12, 7, 16)) },
            new VisitGuide.Zone { name = "Chapelle", bounds = new Bounds(new Vector3(9.6f, 3, 22), new Vector3(6, 7, 10)) },
        };
        var zoneNames = guide.zones.Select(z => z.name).ToList();
        var narration = JsonUtility.FromJson<Narration>("{\"l\":" + File.ReadAllText("Docs/narration.json") + "}");
        guide.lines = narration.l.Select(n => new VisitGuide.Line
        {
            clip = Clip("Voix/" + n.id),
            text = n.text,
            zone = zoneNames.IndexOf(n.zone),
        }).ToArray();
        Subtitles(guide, cam.transform);
        guideGo.AddComponent<LightBudget>().head = cam.transform;
        ComfortVignette(rig, cam.transform);
    }

    static void ImportAudio()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            var s = imp.defaultSampleSettings;
            bool music = path.Contains("musique");
            var wanted = music ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            if (imp.forceToMono && s.loadType == wanted && s.compressionFormat == AudioCompressionFormat.Vorbis) continue;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.5f;
            imp.defaultSampleSettings = s;
            imp.forceToMono = true;
            imp.SaveAndReimport();
        }
    }

    static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{name}.wav");
        if (clip == null) throw new System.Exception("Son introuvable : " + name);
        return clip;
    }

    static AudioSource Source(string name, Vector3 pos, AudioClip clip, float volume, float spatial,
        float minDistance, float maxDistance, Transform parent, bool loop = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var a = go.AddComponent<AudioSource>();
        a.clip = clip;
        a.volume = volume;
        a.loop = loop;
        a.playOnAwake = loop && clip != null;
        a.spatialBlend = spatial;
        a.rolloffMode = AudioRolloffMode.Logarithmic;
        a.minDistance = minDistance;
        a.maxDistance = maxDistance;
        a.dopplerLevel = 0;
        return a;
    }

    static void Musicians(Transform life)
    {
        var root = new GameObject("Musiciens").transform;
        root.SetParent(life);
        var previous = zone;
        foreach (var (pos, robe) in musicians)
        {
            var fig = new GameObject("Musicien").transform;
            fig.SetParent(root);
            fig.position = pos;
            zone = fig;
            Cone("Robe", Vector3.zero, 0.34f, 1.35f, 10, robe);
            Sphere("Tete", Vector3.up * 1.32f, Vector3.one * 0.26f, linen);
            Sphere("Coiffe", Vector3.up * 1.43f, new Vector3(0.3f, 0.14f, 0.3f), robe);
            var lutePivot = new GameObject("Luth").transform;
            lutePivot.SetParent(fig, false);
            lutePivot.localPosition = new Vector3(0.1f, 0.85f, 0.26f);
            zone = lutePivot;
            Sphere("Caisse", Vector3.zero, new Vector3(0.24f, 0.32f, 0.12f), gold);
            Box("Manche", new Vector3(-0.08f, 0.24f, 0), new Vector3(0.04f, 0.3f, 0.03f), wood, 1f, false, 0).transform.localRotation = Quaternion.Euler(0, 0, 25);
            zone = fig;
            var sway = new SerializedObject(fig.gameObject.AddComponent<Sway>());
            sway.FindProperty("strummer").objectReferenceValue = lutePivot;
            sway.FindProperty("speed").floatValue = 84f / 60f * Mathf.PI;
            sway.ApplyModifiedPropertiesWithoutUndo();
        }
        zone = previous;
    }

    static void Grabbables(Transform life)
    {
        var root = new GameObject("ObjetsASaisir").transform;
        root.SetParent(life);
        var previous = zone;
        zone = root;
        foreach (var p in grabSpots)
            MakeGrabbable(Cylinder("Gobelet", p, 0.05f, 0.17f, 8, gold, true), 0.3f);
        foreach (float z in new[] { 15.9f, 16.9f })
        {
            var fruit = Sphere("Grenade", new Vector3(1.2f, 0.98f, z), new Vector3(0.11f, 0.11f, 0.11f), red);
            fruit.AddComponent<SphereCollider>();
            MakeGrabbable(fruit, 0.2f);
        }
        zone = previous;
    }

    static void MakeGrabbable(GameObject go, float mass)
    {
        var body = go.AddComponent<Rigidbody>();
        body.mass = mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var grab = go.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
    }

    static void Subtitles(VisitGuide guide, Transform cam)
    {
        var canvasGo = new GameObject("SousTitres", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(cam, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(1100, 220);
        rect.localPosition = new Vector3(0, -0.32f, 1.25f);
        rect.localRotation = Quaternion.Euler(8, 0, 0);
        rect.localScale = Vector3.one * 0.001f;

        var panel = new GameObject("Bandeau", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGo.transform, false);
        var pr = (RectTransform)panel.transform;
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.08f, 0.85f);

        var textGo = new GameObject("Texte", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(panel.transform, false);
        var tr = (RectTransform)textGo.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(40, 18); tr.offsetMax = new Vector2(-40, -18);
        var text = textGo.GetComponent<TextMeshProUGUI>();
        text.fontSize = 52;
        text.color = Palette.Linen;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        guide.subtitle = text;
        guide.subtitlePanel = panel;
    }

    /// Assombrit les bords de la vue pendant la marche, la teleportation et la rotation (anti-mal des transports).
    static void ComfortVignette(Unity.XR.CoreUtils.XROrigin rig, Transform cam)
    {
        var path = AssetDatabase.FindAssets("TunnelingVignette t:Prefab", new[] { "Assets/Samples" })
            .Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileNameWithoutExtension(p) == "TunnelingVignette");
        var vignette = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), cam);
        var controller = vignette.GetComponent<TunnelingVignetteController>();
        controller.locomotionVignetteProviders.Clear();
        foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>(true))
        {
            var t = provider.GetType().Name;
            if (t.Contains("Move") && !t.Contains("Grab") || t.Contains("Teleport") || t.Contains("Turn"))
                controller.locomotionVignetteProviders.Add(new LocomotionVignetteProvider { locomotionProvider = provider, enabled = true });
        }
        EditorUtility.SetDirty(controller);
    }

    /// Halo additif autour d'une flamme : remplace le bloom, coupe sur Quest (pas de HDR).
    static void Halo(Transform flames, float size)
    {
        var go = new GameObject("Halo");
        go.transform.SetParent(flames, false);
        go.transform.localPosition = Vector3.up * size * 0.08f;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size);
        main.startColor = new Color(Palette.Flame.r, Palette.Flame.g * 0.8f, Palette.Flame.b * 0.6f, 0.16f);
        main.maxParticles = 4;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ps.emission;
        emission.rateOverTime = 5;
        var shape = ps.shape;
        shape.enabled = false;
        var colors = ps.colorOverLifetime;
        colors.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.4f), new GradientAlphaKey(0, 1) });
        colors.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = flame;
        r.sortingFudge = -10;
    }
}
