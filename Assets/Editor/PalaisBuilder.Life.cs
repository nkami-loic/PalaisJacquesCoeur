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

    [System.Serializable] class NarrationLine { public string id, zone, text, text_en; }
    [System.Serializable] class Narration { public NarrationLine[] l; }
    [System.Serializable] class QuestionData { public string id, question, question_en, text, text_en; }
    [System.Serializable] class Questions { public QuestionData[] l; }

    static void Life()
    {
        ImportAudio();
        var life = new GameObject("Vie").transform;
        var rig = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var cam = rig.Camera;

        Musicians(life);
        Grabbables(life);
        Guests(life);
        ReverbZones(life);
        MottoCarving(life);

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
        guide.voice.GetComponent<SoundGroup>().kind = SoundGroup.Kind.Voice;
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
            clipEn = OptionalClip("Voix/" + n.id + "_en"),
            text = n.text,
            textEn = n.text_en,
            zone = zoneNames.IndexOf(n.zone),
        }).ToArray();
        Subtitles(guide, cam.transform);
        guideGo.AddComponent<LightBudget>().head = cam.transform;
        ComfortVignette(rig, cam.transform);
        HeadVeil(cam);
        if (rig.GetComponent<SeatedMode>() == null) rig.gameObject.AddComponent<SeatedMode>();
        Avatar(life, guide, cam.transform);
        Menu(life, cam.transform);
        PointsOfInterest(life, guide, cam.transform);
        PaintingsOnWalls(life, cam.transform);
        var relatives = KeyCharacters(life, guide, cam.transform);
        TableObjects(life, cam.transform);
        MoreInteractions(life);
        DwellEverywhere(life);

        // Les voix restent seches (comprehension) ; la musique et les ambiances baissent quand on parle.
        var answers = Object.FindFirstObjectByType<VisitMenu>().answerVoice;
        guide.voice.bypassReverbZones = true;
        answers.bypassReverbZones = true;
        guideGo.AddComponent<AudioDucker>().voices = new[] { guide.voice, answers }.Concat(relatives).ToArray();
        Portal(rig);
    }

    static AudioClip OptionalClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{name}.wav");

    /// Menu pause : reglages et questions au guide (reponses enregistrees).
    static void Menu(Transform life, Transform cam)
    {
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule));
        var go = new GameObject("Menu");
        go.transform.SetParent(life);
        go.SetActive(false);
        var menu = go.AddComponent<VisitMenu>();
        menu.head = cam;
        menu.answerVoice = Source("VoixReponses", Vector3.zero, null, 1f, 0, 1, 10, go.transform, false);
        menu.answerVoice.ignoreListenerPause = true;
        menu.answerVoice.priority = 0;
        menu.answerVoice.GetComponent<SoundGroup>().kind = SoundGroup.Kind.Voice;
        var data = JsonUtility.FromJson<Questions>("{\"l\":" + File.ReadAllText("Docs/questions.json") + "}");
        menu.questions = data.l.Select(q => new VisitMenu.Question
        {
            question = q.question, questionEn = q.question_en,
            text = q.text, textEn = q.text_en,
            clip = OptionalClip("Voix/" + q.id), clipEn = OptionalClip("Voix/" + q.id + "_en"),
        }).ToArray();
        go.SetActive(true);
    }

    /// Jacques Coeur en personne, stylise comme les musiciens : robe longue, chaperon rouge, bras articules.
    static void Avatar(Transform life, VisitGuide guide, Transform cam)
    {
        var fig = new GameObject("AvatarGuide").transform;
        fig.SetParent(life);
        var previous = zone;
        zone = fig;
        Cone("Robe", Vector3.zero, 0.36f, 1.45f, 12, blue);
        Cylinder("Fourrure", new Vector3(0, 0, 0), 0.37f, 0.08f, 12, linen, false);
        Cylinder("Ceinture", new Vector3(0, 0.92f, 0), 0.2f, 0.06f, 12, gold, false);
        Sphere("Torse", new Vector3(0, 1.08f, 0), new Vector3(0.38f, 0.62f, 0.3f), blue);
        Sphere("Epaules", new Vector3(0, 1.3f, 0), new Vector3(0.46f, 0.2f, 0.3f), blue);
        Box("Bourse", new Vector3(0.12f, 0.82f, 0.15f), new Vector3(0.09f, 0.12f, 0.04f), red, 1f, false);
        Cylinder("Col", new Vector3(0, 1.32f, 0), 0.1f, 0.12f, 10, linen, false);
        var headPivot = new GameObject("Tete").transform;
        headPivot.SetParent(fig, false);
        headPivot.localPosition = new Vector3(0, 1.45f, 0);
        zone = headPivot;
        Sphere("Visage", new Vector3(0, 0.13f, 0), new Vector3(0.24f, 0.28f, 0.25f), linen);
        foreach (float sx in new[] { -0.045f, 0.045f })
            Sphere("Oeil", new Vector3(sx, 0.16f, 0.112f), new Vector3(0.03f, 0.022f, 0.015f), iron);
        Sphere("Nez", new Vector3(0, 0.12f, 0.125f), new Vector3(0.035f, 0.05f, 0.04f), linen);
        Box("Bouche", new Vector3(0, 0.065f, 0.112f), new Vector3(0.05f, 0.008f, 0.01f), red, 1f, false);
        Sphere("Chaperon", new Vector3(0, 0.27f, -0.01f), new Vector3(0.32f, 0.15f, 0.32f), red);
        Sphere("Bourrelet", new Vector3(0, 0.22f, 0), new Vector3(0.34f, 0.09f, 0.34f), red);
        var tail = Cone("Cornette", new Vector3(0.1f, 0.25f, -0.12f), 0.06f, 0.45f, 8, red);
        tail.transform.localRotation = Quaternion.Euler(-150, 0, 20);
        zone = fig;
        Transform Arm(string name, float side)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(fig, false);
            pivot.localPosition = new Vector3(0.2f * side, 1.3f, 0);
            pivot.localRotation = Quaternion.Euler(0, 0, 5 * side);
            zone = pivot;
            Cylinder("Manche", new Vector3(0, -0.56f, 0), 0.065f, 0.56f, 8, blue, false);
            Cylinder("Poignet", new Vector3(0, -0.6f, 0), 0.07f, 0.06f, 8, linen, false);
            Sphere("Main", new Vector3(0, -0.66f, 0), Vector3.one * 0.09f, linen);
            zone = fig;
            return pivot;
        }
        var right = Arm("BrasDroit", 1);
        var left = Arm("BrasGauche", -1);
        zone = previous;
        foreach (var r in fig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Modele 3D fourni (Assets/Modeles/JacquesCoeur) : remplace la silhouette en formes simples.
        var model = JacquesCoeurModel();
        if (model != null)
        {
            foreach (var mr in fig.GetComponentsInChildren<MeshRenderer>().ToArray()) Object.DestroyImmediate(mr.gameObject);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
            body.name = "Modele";
            body.transform.SetParent(fig, false);
            body.transform.localScale = Vector3.one * ModelHeight;
            body.transform.localPosition = new Vector3(0, ModelHeight * 0.5f, 0);
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = JacquesCoeurMaterial();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        var avatar = fig.gameObject.AddComponent<GuideAvatar>();
        if (model != null) avatar.body = fig.Find("Modele");
        avatar.guide = guide;
        avatar.visitor = cam;
        avatar.head = headPivot;
        avatar.pointingArm = right;
        avatar.restingArm = left;
        avatar.voice = guide.voice;
        avatar.mouth = headPivot.Find("Bouche");
        avatar.eyes = headPivot.Cast<Transform>().Where(c => c.name == "Oeil").ToArray();
        var courtyard = new Vector3(1.4f, 0, -6.2f);
        var hall = new Vector3(-2.6f, 0, 16.2f);
        var table = new Vector3(3.7f, 0, 18.2f);
        var chapel = new Vector3(10.9f, 0, 22.2f);
        avatar.stops = new[]
        {
            new GuideAvatar.Stop { position = courtyard },
            new GuideAvatar.Stop { position = courtyard, point = true, pointAt = new Vector3(0, 5, 11) },
            new GuideAvatar.Stop { position = courtyard, point = true, pointAt = new Vector3(-14.5f, 12, -3) },
            new GuideAvatar.Stop { position = hall, point = true, pointAt = new Vector3(-6, 2.4f, 19.6f) },
            new GuideAvatar.Stop { position = table, point = true, pointAt = new Vector3(1.2f, 0.9f, 19.6f) },
            new GuideAvatar.Stop { position = chapel, point = true, pointAt = new Vector3(9.6f, 6.2f, 22.5f) },
            new GuideAvatar.Stop { position = chapel },
        };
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
        go.AddComponent<SoundGroup>();
        return a;
    }

    static void Musicians(Transform life)
    {
        var root = new GameObject("Musiciens").transform;
        root.SetParent(life);
        var previous = zone;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(GuestModelPath);
        int n = 0;
        foreach (var (pos, robe) in musicians)
        {
            var fig = new GameObject("Musicien").transform;
            fig.SetParent(root);
            fig.position = pos;
            fig.rotation = Quaternion.LookRotation(Vector3.forward); // tournes vers la salle
            zone = fig;
            Transform strummer;
            if (model != null) strummer = MusicianModel(fig, model, n++);
            else
            {
                Cone("Robe", Vector3.zero, 0.34f, 1.35f, 10, robe);
                Sphere("Tete", Vector3.up * 1.32f, Vector3.one * 0.26f, linen);
                Sphere("Coiffe", Vector3.up * 1.43f, new Vector3(0.3f, 0.14f, 0.3f), robe);
                var lutePivot = new GameObject("Luth").transform;
                lutePivot.SetParent(fig, false);
                lutePivot.localPosition = new Vector3(0.1f, 0.85f, 0.26f);
                zone = lutePivot;
                Sphere("Caisse", Vector3.zero, new Vector3(0.24f, 0.32f, 0.12f), gold);
                Box("Manche", new Vector3(-0.08f, 0.24f, 0), new Vector3(0.04f, 0.3f, 0.03f), wood, 1f, false, 0).transform.localRotation = Quaternion.Euler(0, 0, 25);
                strummer = lutePivot;
            }
            zone = fig;
            var sway = new SerializedObject(fig.gameObject.AddComponent<Sway>());
            sway.FindProperty("strummer").objectReferenceValue = strummer;
            sway.FindProperty("speed").floatValue = 84f / 60f * Mathf.PI;
            sway.ApplyModifiedPropertiesWithoutUndo();
        }
        zone = previous;
    }

    /// Musicien de la tribune : le modele des convives, debout, un luth contre lui. La main droite
    /// gratte les cordes (Sway la fait battre), la gauche tient le manche.
    static Transform MusicianModel(Transform fig, GameObject model, int index)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, fig);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Corps";
        var t = go.transform;
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        var an = go.GetComponent<Animator>();
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        // Assis sur un tabouret : debout, la tete touchait les poutres du plafond.
        t.localScale = Vector3.one * 0.9f;
        var fwd = t.forward; var right = t.right;
        foreach (var (up, low, foot) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                                               (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
        {
            Aim(B(up), B(low), (fwd - Vector3.up * 0.1f).normalized);
            Aim(B(low), B(foot), (-Vector3.up + fwd * 0.12f).normalized);
        }
        var previous = zone;
        zone = fig;
        Cylinder("Tabouret", new Vector3(0, 0, -0.05f), 0.2f, 0.42f, 10, wood, false);
        zone = previous;
        t.position += fig.position + Vector3.up * 0.52f - fig.forward * 0.05f - B(HumanBodyBones.Hips).position;

        // Bras d'abord (la main gauche vers le manche, la droite sur la caisse), puis le luth pose entre les mains.
        Aim(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), (-Vector3.up + fwd * 0.45f - right * 0.3f).normalized);
        Aim(B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), (fwd * 0.5f + Vector3.up * 0.55f + right * 0.55f).normalized);
        Aim(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), (-Vector3.up + fwd * 0.35f + right * 0.15f).normalized);
        Aim(B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), (fwd * 0.7f - right * 0.6f + Vector3.up * 0.1f).normalized);

        var leftHand = B(HumanBodyBones.LeftHand).position;
        var rightHand = B(HumanBodyBones.RightHand).position;
        var lute = new GameObject("Luth").transform;
        lute.SetParent(fig, false);
        // Caisse sous la main droite, contre le ventre ; manche tendu vers la main gauche.
        var body = rightHand + fwd * 0.02f - Vector3.up * 0.03f;
        var along = (leftHand - body).normalized;
        lute.SetPositionAndRotation(body, Quaternion.LookRotation(fwd, along));
        float reach = Vector3.Distance(leftHand, body);
        zone = lute;
        Sphere("Caisse", Vector3.zero, new Vector3(0.28f, 0.34f, 0.12f), gold);
        Sphere("Rose", new Vector3(0, 0.03f, 0.06f), new Vector3(0.07f, 0.07f, 0.01f), wood);
        Box("Manche", new Vector3(0, reach / 2 + 0.06f, 0.02f), new Vector3(0.05f, reach, 0.035f), wood, 1f, false, 0);
        Box("Cheviller", new Vector3(0, reach + 0.12f, -0.01f), new Vector3(0.06f, 0.1f, 0.03f), wood, 1f, false, 0).transform.localRotation = Quaternion.Euler(-35, 0, 0);
        zone = previous;

        Recolor(go, GuestCloth[(index * 3 + 1) % GuestCloth.Length]);
        var strumHand = B(HumanBodyBones.RightHand);
        Object.DestroyImmediate(an);
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = false; r.quality = SkinQuality.Bone2; }
        foreach (var r in fig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return strumHand;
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
        go.AddComponent<GrabHaptics>();
    }

    static void Subtitles(VisitGuide guide, Transform cam)
    {
        // Pas enfant de la camera : il suit le regard en douceur (SubtitleFollow).
        var canvasGo = new GameObject("SousTitres", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(guide.transform.parent, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(1100, 220);
        rect.position = cam.position + new Vector3(0, -0.3f, 1.3f);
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
        var follow = canvasGo.AddComponent<SubtitleFollow>();
        follow.head = cam;
        follow.panel = panel;
    }

    /// Voile noir devant les yeux, active quand la tete traverse un mur.
    static void HeadVeil(Camera cam)
    {
        cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.05f);
        var canvasGo = new GameObject("VoileTete", typeof(RectTransform), typeof(Canvas));
        canvasGo.transform.SetParent(cam.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 200;
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(800, 800);
        rect.localPosition = new Vector3(0, 0, 0.08f);
        rect.localScale = Vector3.one * 0.001f;
        var veil = new GameObject("Voile", typeof(RectTransform), typeof(Image));
        veil.transform.SetParent(canvasGo.transform, false);
        var vr = (RectTransform)veil.transform;
        vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero;
        var img = veil.GetComponent<Image>();
        img.color = new Color(0, 0, 0, 0);
        img.raycastTarget = false;
        img.enabled = false;
        cam.gameObject.AddComponent<HeadClipFade>().veil = img;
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
        vignette.AddComponent<VignetteSetting>();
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
