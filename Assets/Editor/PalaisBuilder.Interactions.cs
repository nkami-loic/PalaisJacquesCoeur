using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// Tableaux avec bulle d'informations, proches de Jacques Coeur a qui parler, objets de table a prendre et poser.
/// Contenus sources : Docs/tableaux.json, Docs/personnages.json (voir HISTORICAL_SOURCE_REGISTER.md).
public static partial class PalaisBuilder
{
    /// Images des tableaux (hors de Assets/Palais, qui est regenere a chaque construction).
    const string PaintingsDir = "Assets/Tableaux";

    [System.Serializable] class PaintingData { public string id, image, title, title_en, credit, credit_en, text, text_en, note, note_en; }
    [System.Serializable] class Paintings { public PaintingData[] l; }
    [System.Serializable] class CharacterLine { public string id, who, text, text_en; }
    [System.Serializable] class CharacterLines { public CharacterLine[] l; }

    static T[] ReadJson<T, TList>(string file, System.Func<TList, T[]> get) =>
        get(JsonUtility.FromJson<TList>("{\"l\":" + File.ReadAllText("Docs/" + file) + "}"));

    // ---------------------------------------------------------------- Bulles

    /// Bulle en monde : titre dore, credit, texte. Cachee au depart.
    static InfoBubble Bubble(string name, Transform parent, Vector3 pos, float width, float height, Transform head, bool small = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one * 0.001f;

        // Filet dore : un fond dore, recouvert d'un fond sombre un peu plus petit.
        var border = new GameObject("Filet", typeof(RectTransform), typeof(Image));
        border.transform.SetParent(go.transform, false);
        Stretch((RectTransform)border.transform, 0);
        border.GetComponent<Image>().color = Palette.Gold;
        var panel = new GameObject("Fond", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(go.transform, false);
        Stretch((RectTransform)panel.transform, 3);
        panel.GetComponent<Image>().color = new Color(0.05f, 0.035f, 0.02f, 0.96f);

        TMP_Text Text(string n, float y0, float y1, float size, Color color, FontStyles style)
        {
            var t = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI));
            t.transform.SetParent(go.transform, false);
            var r = (RectTransform)t.transform;
            r.anchorMin = new Vector2(0, y0);
            r.anchorMax = new Vector2(1, y1);
            r.offsetMin = new Vector2(28, 0);
            r.offsetMax = new Vector2(-28, 0);
            var tmp = t.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = size;
            tmp.enableAutoSizing = true;   // jamais de texte qui deborde de la bulle
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = size * 0.72f;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        var bubble = go.AddComponent<InfoBubble>();
        bubble.head = head;
        if (small)
        {
            bubble.title = Text("Titre", 0.55f, 0.92f, 30, Palette.Gold, FontStyles.Bold);
            bubble.body = Text("Texte", 0.05f, 0.58f, 21, Palette.Linen, FontStyles.Normal);
        }
        else
        {
            bubble.title = Text("Titre", 0.8f, 0.95f, 36, Palette.Gold, FontStyles.Bold);
            bubble.credit = Text("Credit", 0.69f, 0.8f, 22, new Color(0.85f, 0.78f, 0.62f), FontStyles.Italic);
            bubble.body = Text("Texte", 0.04f, 0.68f, 26, Palette.Linen, FontStyles.Normal);
        }
        go.SetActive(false);
        return bubble;
    }

    static void Stretch(RectTransform r, float inset)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
    }

    static string Join(string a, string b) => string.IsNullOrEmpty(b) ? a : a + "\n<size=80%><i>" + b + "</i></size>";

    // ---------------------------------------------------------------- Tableaux

    static void PaintingsOnWalls(Transform life, Transform head)
    {
        var root = new GameObject("Tableaux").transform;
        root.SetParent(life);
        var data = ReadJson<PaintingData, Paintings>("tableaux.json", p => p.l).ToDictionary(p => p.id);
        // Murs libres de la salle des festins : ouest (entre flambeaux et cheminee), est (pres de la porte de la chapelle).
        var places = new (string id, Vector3 center, Vector3 normal, float height)[]
        {
            ("t1_charles7", new Vector3(-5.96f, 2.35f, 16.0f), Vector3.right, 0.95f),
            ("t3_portrait_jc", new Vector3(-5.96f, 2.35f, 23.45f), Vector3.right, 1.15f),
            ("t2_atlas", new Vector3(5.96f, 2.3f, 18.75f), Vector3.left, 0.95f),
        };
        var previous = zone;
        foreach (var (id, center, normal, height) in places)
        {
            var d = data[id];
            // Images du domaine public (Wikimedia Commons, voir le registre des sources) : 1024 px max sur Quest.
            if (AssetImporter.GetAtPath(PaintingsDir + "/" + d.image) is TextureImporter ti)
            {
                var android = ti.GetPlatformTextureSettings("Android");
                if (!android.overridden || android.maxTextureSize != 1024 || ti.wrapMode != TextureWrapMode.Clamp)
                {
                    android.overridden = true;
                    android.maxTextureSize = 1024;
                    android.format = TextureImporterFormat.ASTC_6x6;
                    ti.SetPlatformTextureSettings(android);
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaintingsDir + "/" + d.image);
            float aspect = tex != null ? (float)tex.width / tex.height : 0.8f;
            float width = height * aspect;

            var go = new GameObject("Tableau_" + id, typeof(BoxCollider));
            go.transform.SetParent(root);
            go.transform.position = center;
            go.transform.rotation = Quaternion.LookRotation(normal);
            go.GetComponent<BoxCollider>().size = new Vector3(width + 0.16f, height + 0.16f, 0.12f);
            go.AddComponent<XRSimpleInteractable>();

            // Toile (quad tourne vers la salle) et cadre dore.
            var canvasMat = Lit("Tableau_" + id, tex != null ? Color.white : new Color(0.18f, 0.12f, 0.07f), tex, null, 0.25f, 0,
                tex != null ? new Color(0.22f, 0.22f, 0.22f) : (Color?)null, tex);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Toile";
            quad.transform.SetParent(go.transform, false);
            quad.transform.localPosition = new Vector3(0, 0, 0.035f);
            quad.transform.localRotation = Quaternion.Euler(0, 180, 0);
            quad.transform.localScale = new Vector3(width, height, 1);
            quad.GetComponent<Renderer>().sharedMaterial = canvasMat;
            zone = go.transform;
            const float f = 0.07f;
            Box("Cadre", new Vector3(0, height / 2 + f / 2, 0.02f), new Vector3(width + 2 * f, f, 0.05f), gold, 1f, false);
            Box("Cadre", new Vector3(0, -height / 2 - f / 2, 0.02f), new Vector3(width + 2 * f, f, 0.05f), gold, 1f, false);
            Box("Cadre", new Vector3(-width / 2 - f / 2, 0, 0.02f), new Vector3(f, height, 0.05f), gold, 1f, false);
            Box("Cadre", new Vector3(width / 2 + f / 2, 0, 0.02f), new Vector3(f, height, 0.05f), gold, 1f, false);
            var marker = Sphere("Lueur", new Vector3(0, -height / 2 - 0.17f, 0.06f), Vector3.one * 0.06f, glassWarm);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Bulle a cote du tableau, a hauteur des yeux, un peu decollee du mur.
            // Sous le tableau, a hauteur des yeux, decollee du mur : rien a cote ne la cache (flambeaux, portes).
            var bubble = Bubble("Bulle_" + id, root, new Vector3(center.x, 1.42f, center.z) + normal * 0.6f, 640, 400, head);
            bubble.titleFr = d.title; bubble.titleEn = d.title_en;
            bubble.creditFr = d.credit; bubble.creditEn = d.credit_en;
            bubble.bodyFr = Join(d.text, d.note); bubble.bodyEn = Join(d.text_en, d.note_en);
            var info = go.AddComponent<PaintingInfo>();
            info.bubble = bubble;
            info.marker = marker.transform;
        }
        zone = previous;
    }

    // ---------------------------------------------------------------- Personnages

    /// Jean Coeur (son fils, archeveque de Bourges) : on le vise, il parle.
    /// Macee de Leodepart (son epouse) est retiree tant qu'il n'y a pas de modele 3D de femme ;
    /// ses repliques restent dans personnages.json pour le jour ou elle reviendra.
    static AudioSource[] KeyCharacters(Transform life, VisitGuide guide, Transform head)
    {
        var root = new GameObject("Proches").transform;
        root.SetParent(life);
        var lines = ReadJson<CharacterLine, CharacterLines>("personnages.json", p => p.l);
        VisitGuide.Line[] LinesOf(string who) => lines.Where(l => l.who == who).Select(l => new VisitGuide.Line
        {
            clip = OptionalClip("Voix/" + l.id),
            clipEn = OptionalClip("Voix/" + l.id + "_en"),
            text = l.text,
            textEn = l.text_en,
        }).ToArray();

        var jean = Person(root, "JeanCoeur", new Vector3(0f, 0, 26.5f), Quaternion.LookRotation(Vector3.back), true);
        var voices = new List<AudioSource>();
        foreach (var (talker, who) in new[] { (jean, "Jean Cœur") })
        {
            talker.guide = guide;
            talker.visitor = head;
            talker.lines = LinesOf(who);
            // Panneau a cote de lui, a hauteur des yeux, pour lire ce qu'il dit.
            var spot = talker.transform.position + talker.body.rotation * new Vector3(-0.95f, 1.55f, 0.35f);
            var bubble = Bubble("Bulle_" + talker.name, root, spot, 640, 400, head);
            bubble.titleFr = bubble.titleEn = who;
            bubble.creditFr = "Archevêque de Bourges, fils de Jacques Cœur";
            bubble.creditEn = "Archbishop of Bourges, son of Jacques Cœur";
            talker.bubble = bubble;
            voices.Add(talker.voice);
        }
        return voices.ToArray();
    }

    static CharacterTalk Person(Transform root, string name, Vector3 pos, Quaternion facing, bool archbishop)
    {
        var fig = new GameObject(name, typeof(CapsuleCollider)).transform;
        fig.SetParent(root);
        fig.position = pos;
        var capsule = fig.GetComponent<CapsuleCollider>();
        capsule.center = new Vector3(0, 0.95f, 0);
        capsule.height = 1.9f;
        capsule.radius = 0.38f;
        fig.gameObject.AddComponent<XRSimpleInteractable>();

        var previous = zone;
        var body = new GameObject("Corps").transform;
        body.SetParent(fig, false);
        body.rotation = facing;
        zone = body;
        // Jean Coeur prend le modele 3D des convives, vetu en archeveque.
        var model = archbishop ? AssetDatabase.LoadAssetAtPath<GameObject>(GuestModelPath) : null;
        var headPivot = model != null ? StandingArchbishop(body, model) : PrimitivePerson(body, archbishop);
        zone = fig;
        var marker = Sphere("Lueur", new Vector3(0, archbishop ? 2.15f : 2.1f, 0), Vector3.one * 0.07f, glassWarm);
        zone = previous;
        foreach (var r in fig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var voice = Source("Voix", headPivot.position, null, 1f, 0.9f, 1.2f, 14, headPivot, false);
        voice.playOnAwake = false;
        voice.bypassReverbZones = true;
        voice.priority = 16;
        voice.GetComponent<SoundGroup>().kind = SoundGroup.Kind.Voice;

        var talk = fig.gameObject.AddComponent<CharacterTalk>();
        talk.voice = voice;
        talk.head = headPivot;
        talk.body = body;
        talk.marker = marker.transform;
        return talk;
    }

    /// Silhouette simple (cones et spheres), quand aucun modele 3D ne convient.
    static Transform PrimitivePerson(Transform body, bool archbishop)
    {
        Transform headPivot;
        if (archbishop)
        {
            Cone("Aube", Vector3.zero, 0.3f, 1.42f, 12, linen);
            Cone("Chape", new Vector3(0, 0.12f, -0.01f), 0.37f, 1.32f, 12, red);
            Box("Orfroi", new Vector3(0, 0.95f, 0.2f), new Vector3(0.12f, 0.6f, 0.02f), gold, 1f, false);
            Sphere("Epaules", new Vector3(0, 1.32f, 0), new Vector3(0.46f, 0.2f, 0.32f), gold);
            // Crosse d'archeveque tenue a droite.
            Cylinder("Crosse", new Vector3(0.32f, 0, 0.12f), 0.018f, 1.85f, 8, gold, false);
            Sphere("Volute", new Vector3(0.32f, 1.9f, 0.12f), new Vector3(0.14f, 0.16f, 0.05f), gold);
        }
        else
        {
            // Rouge : le bleu sombre disparait dans la penombre de la salle.
            Cone("Houppelande", Vector3.zero, 0.36f, 1.4f, 12, red);
            Sphere("Buste", new Vector3(0, 1.18f, 0), new Vector3(0.36f, 0.4f, 0.27f), red);
            Box("Ceinture", new Vector3(0, 1.02f, 0), new Vector3(0.34f, 0.06f, 0.26f), gold, 1f, false);
            Sphere("Epaules", new Vector3(0, 1.32f, 0), new Vector3(0.42f, 0.16f, 0.26f), red);
        }
        foreach (float s in new[] { -1f, 1f })
        {
            Cylinder("Manche", new Vector3(s * 0.22f, 0.72f, 0.04f), 0.06f, 0.58f, 8, red, false);
            Sphere("Main", new Vector3(s * 0.22f, 0.72f, 0.06f), Vector3.one * 0.08f, linen);
        }
        headPivot = new GameObject("Tete").transform;
        headPivot.SetParent(body, false);
        headPivot.localPosition = new Vector3(0, 1.42f, 0);
        zone = headPivot;
        Sphere("Visage", new Vector3(0, 0.12f, 0), new Vector3(0.2f, 0.25f, 0.21f), linen);
        foreach (float sx in new[] { -0.04f, 0.04f })
            Sphere("Oeil", new Vector3(sx, 0.15f, 0.095f), new Vector3(0.026f, 0.018f, 0.014f), iron);
        if (archbishop)
        {
            var mitre = Cone("Mitre", new Vector3(0, 0.22f, 0), 0.12f, 0.32f, 4, linen);
            mitre.transform.localScale = new Vector3(1f, 1f, 0.55f);
            Box("Bande", new Vector3(0, 0.3f, 0.07f), new Vector3(0.04f, 0.18f, 0.01f), gold, 1f, false);
        }
        else
        {
            var hennin = Cone("Hennin", new Vector3(0, 0.2f, -0.03f), 0.1f, 0.5f, 10, gold);
            hennin.transform.localRotation = Quaternion.Euler(-25, 0, 0);
            Sphere("Bandeau", new Vector3(0, 0.22f, 0), new Vector3(0.23f, 0.06f, 0.23f), gold);
            var veil = Cone("Voile", new Vector3(0, -0.05f, -0.12f), 0.16f, 0.5f, 8, linen);
            veil.transform.localRotation = Quaternion.Euler(-160, 0, 0);
        }
        return headPivot;
    }

    /// Jean Coeur, archeveque de Bourges : le modele des convives debout, chape rouge, mitre et crosse.
    static Transform StandingArchbishop(Transform body, GameObject model)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, body);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Archeveque";
        var fig = go.transform;
        fig.localPosition = Vector3.zero;
        fig.localRotation = Quaternion.identity;
        var an = go.GetComponent<Animator>();
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        // Taille d'un homme debout (1,75 m), mesuree de la plante des pieds au sommet de la tete.
        var top = B(HumanBodyBones.Head).position.y + 0.12f;
        fig.localScale *= 1.75f / Mathf.Max(0.5f, top - fig.position.y);
        var fwd = fig.forward; var right = fig.right;

        // Bras le long du corps, mains jointes devant ; la droite tient la crosse un peu de cote.
        Aim(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), (-Vector3.up + fwd * 0.15f - right * 0.08f).normalized);
        Aim(B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), (fwd * 0.8f - Vector3.up * 0.2f + right * 0.45f).normalized);
        Aim(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), (-Vector3.up + fwd * 0.2f + right * 0.12f).normalized);
        Aim(B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), (fwd * 0.9f + Vector3.up * 0.1f).normalized);

        Recolor(go, GuestCloth[0]);
        var previous = zone;
        zone = body;
        // Chape rouge qui tombe jusqu'au sol, orfroi dore au milieu.
        float hipY = B(HumanBodyBones.Hips).position.y - body.position.y;
        Spawn("Chape", Frustum(0.36f, 0.2f, hipY + 0.1f, 16), Vector3.zero, red, false);
        Spawn("ChapeDedans", Inside(Frustum(0.36f, 0.2f, hipY + 0.1f, 16)), Vector3.zero, red, false);
        Box("Orfroi", new Vector3(0, (hipY + 0.1f) / 2, 0.29f), new Vector3(0.1f, hipY, 0.02f), gold, 1f, false).transform.localRotation = Quaternion.Euler(-9, 0, 0);
        // Crosse dans la main droite.
        var grip = B(HumanBodyBones.RightMiddleProximal) ?? B(HumanBodyBones.RightHand);
        var hand = grip.position;
        var foot = body.InverseTransformPoint(new Vector3(hand.x, body.position.y, hand.z));
        Cylinder("Crosse", foot, 0.018f, 1.95f, 8, gold, false);
        Sphere("Volute", foot + Vector3.up * 2.0f, new Vector3(0.14f, 0.16f, 0.05f), gold);
        // Mitre sur la tete, qui suit ses mouvements.
        var head = B(HumanBodyBones.Head);
        var mitreRoot = new GameObject("Mitre").transform;
        mitreRoot.SetParent(head, false);
        mitreRoot.SetPositionAndRotation(head.position + Vector3.up * 0.14f, body.rotation);
        mitreRoot.localScale = new Vector3(1 / head.lossyScale.x, 1 / head.lossyScale.y, 1 / head.lossyScale.z);
        zone = mitreRoot;
        var mitre = Cone("Mitre", Vector3.zero, 0.12f, 0.3f, 4, linen);
        mitre.transform.localScale = new Vector3(1f, 1f, 0.55f);
        Box("Bande", new Vector3(0, 0.08f, 0.07f), new Vector3(0.04f, 0.18f, 0.01f), gold, 1f, false);
        zone = previous;

        Object.DestroyImmediate(an);
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = false; r.quality = SkinQuality.Bone2; }
        return head;
    }

    // ---------------------------------------------------------------- Objets de table

    static readonly Dictionary<string, (string fr, string en, string textFr, string textEn)> TableLabels = new()
    {
        ["Gobelet"] = ("Gobelet", "Goblet", "Gobelet de métal doré, pour le vin du banquet.", "Gilded metal goblet, for the banquet wine."),
        ["Grenade"] = ("Grenade", "Pomegranate", "Un fruit venu des rives de la Méditerranée.", "A fruit from the shores of the Mediterranean."),
        ["Aiguiere"] = ("Aiguière", "Ewer", "Pour se laver les mains entre les plats : à table, on mange avec les doigts.", "To wash hands between courses: at table, people eat with their fingers."),
        ["BoiteEpices"] = ("Boîte à épices", "Spice box", "Poivre, cannelle, gingembre : les épices du Levant font la fortune de Jacques Cœur.", "Pepper, cinnamon, ginger: spices from the Levant make Jacques Cœur's fortune."),
        ["Hanap"] = ("Hanap", "Hanap", "Grande coupe d'apparat sur pied, pour les toasts d'honneur.", "Tall ceremonial cup on a stem, for toasts of honour."),
        ["Drageoir"] = ("Drageoir", "Comfit dish", "Dragées et épices confites, servies à la fin du repas.", "Sugared almonds and candied spices, served at the end of the meal."),
    };

    /// Nouveaux objets sur la table (en plus des gobelets et grenades) : on les prend, on les pose ; ils reviennent s'ils sont perdus.
    static void TableObjects(Transform life, Transform head)
    {
        var root = GameObject.Find("ObjetsASaisir").transform;
        var previous = zone;
        const float x = 1.2f, top = 0.9f;

        // Aiguiere : panse, col, bec et anse.
        var ewer = Group(root, "Aiguiere", new Vector3(x, top, 18.62f));
        zone = ewer.transform;
        Sphere("Panse", new Vector3(0, 0.1f, 0), new Vector3(0.13f, 0.15f, 0.13f), gold);
        Cylinder("Col", new Vector3(0, 0.15f, 0), 0.03f, 0.12f, 8, gold, false);
        var spout = Cylinder("Bec", new Vector3(0, 0.2f, 0.03f), 0.012f, 0.09f, 6, gold, false);
        spout.transform.localRotation = Quaternion.Euler(50, 0, 0);
        Box("Anse", new Vector3(0, 0.15f, -0.075f), new Vector3(0.02f, 0.11f, 0.02f), gold, 1f, false);
        Body(ewer, new Vector3(0, 0.12f, 0), new Vector3(0.13f, 0.24f, 0.13f), 0.6f);

        // Boite a epices : coffret de bois cercle d'or.
        var box = Group(root, "BoiteEpices", new Vector3(x, top, 20.85f));
        zone = box.transform;
        Box("Coffret", new Vector3(0, 0.045f, 0), new Vector3(0.2f, 0.09f, 0.13f), wood, 1f, false);
        Box("Couvercle", new Vector3(0, 0.1f, 0), new Vector3(0.21f, 0.025f, 0.14f), wood, 1f, false);
        Box("Cerclage", new Vector3(0, 0.06f, 0), new Vector3(0.205f, 0.02f, 0.135f), gold, 1f, false);
        Sphere("Fermoir", new Vector3(0, 0.07f, 0.068f), Vector3.one * 0.02f, gold);
        Body(box, new Vector3(0, 0.055f, 0), new Vector3(0.21f, 0.11f, 0.14f), 0.4f);

        // Hanap : coupe sur pied avec couvercle.
        var hanap = Group(root, "Hanap", new Vector3(x, top, 23.1f));
        zone = hanap.transform;
        Cylinder("Pied", Vector3.zero, 0.045f, 0.015f, 10, gold, false);
        Cylinder("Tige", Vector3.zero, 0.012f, 0.12f, 8, gold, false);
        Cylinder("Coupe", new Vector3(0, 0.12f, 0), 0.055f, 0.1f, 10, gold, false);
        Sphere("Couvercle", new Vector3(0, 0.225f, 0), new Vector3(0.11f, 0.04f, 0.11f), gold);
        Body(hanap, new Vector3(0, 0.12f, 0), new Vector3(0.11f, 0.25f, 0.11f), 0.35f);

        // Drageoir : coupe basse garnie de dragees.
        var drageoir = Group(root, "Drageoir", new Vector3(x, top, 23.65f));
        zone = drageoir.transform;
        Cylinder("Pied", Vector3.zero, 0.04f, 0.05f, 10, gold, false);
        Cylinder("Coupe", new Vector3(0, 0.05f, 0), 0.1f, 0.03f, 12, gold, false);
        foreach (var (dx, dz) in new[] { (0f, 0f), (0.04f, 0.02f), (-0.03f, 0.035f), (0.02f, -0.04f), (-0.04f, -0.02f) })
            Sphere("Dragee", new Vector3(dx, 0.085f, dz), Vector3.one * 0.028f, linen);
        Body(drageoir, new Vector3(0, 0.045f, 0), new Vector3(0.2f, 0.09f, 0.2f), 0.3f);
        zone = previous;

        // Chaque objet a saisir : etiquette quand on le tient, retour a sa place s'il est perdu.
        foreach (var grab in root.GetComponentsInChildren<XRGrabInteractable>())
        {
            var go = grab.gameObject;
            if (go.GetComponent<ReturnHome>() == null) go.AddComponent<ReturnHome>();
            if (!TableLabels.TryGetValue(go.name, out var label)) continue;
            var bubble = Bubble("Etiquette_" + go.name, root, go.transform.position + Vector3.up * 0.25f, 460, 170, head, true);
            bubble.follow = go.transform;
            bubble.titleFr = label.fr; bubble.titleEn = label.en;
            bubble.bodyFr = label.textFr; bubble.bodyEn = label.textEn;
            go.AddComponent<GrabLabel>().bubble = bubble;
        }
    }

    static GameObject Group(Transform root, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root);
        go.transform.position = pos;
        return go;
    }

    /// Une boite de collision pour tout l'objet, puis le rend saisissable.
    static void Body(GameObject go, Vector3 center, Vector3 size, float mass)
    {
        var c = go.AddComponent<BoxCollider>();
        c.center = center;
        c.size = size;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        MakeGrabbable(go, mass);
    }

    // ---------------------------------------------------------------- Petites interactions

    /// Trinquer avec les invites (on les vise, ils levent leur gobelet) et sonner la cloche de la chapelle.
    /// Toute bulle ou element a viser s'active aussi en le visant 3 secondes, sans appuyer.
    static void DwellEverywhere(Transform life)
    {
        foreach (var b in life.GetComponentsInChildren<MonoBehaviour>(true))
            if (b is IDwellTarget && b.GetComponent<DwellTrigger>() == null)
            {
                var d = b.gameObject.AddComponent<DwellTrigger>();
                d.ringMaterial = gold;
                // La bulle : champ "marker" du script, sinon une "Lueur" dans l'objet.
                var field = b.GetType().GetField("marker");
                d.marker = field != null ? field.GetValue(b) as Transform : null;
                if (d.marker == null)
                    foreach (var t in b.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Lueur") { d.marker = t; break; }
            }
    }

    static void MoreInteractions(Transform life)
    {
        foreach (var guest in Object.FindObjectsByType<GuestIdle>(FindObjectsSortMode.None))
        {
            var c = guest.gameObject.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0, 0.45f, 0);
            c.height = 1.1f;
            c.radius = 0.25f;
            var rs = guest.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (rs.Length > 0)
            {
                // Personnage importe : la capsule couvre le buste assis (hanches -> tete).
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                float top = b.max.y, bottom = 0.55f;
                var mid = new Vector3(guest.transform.position.x, (top + bottom) / 2, guest.transform.position.z);
                c.center = guest.transform.InverseTransformPoint(mid);
                c.height = (top - bottom) / guest.transform.lossyScale.y;
                c.radius = 0.28f / guest.transform.lossyScale.y;
            }
            guest.gameObject.AddComponent<XRSimpleInteractable>();
            var cheer = guest.gameObject.AddComponent<ClickReaction>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(cheer.onClick, guest.ToastNow);
        }

        // Corde de cloche, dans l'angle sud-ouest de la chapelle.
        var previous = zone;
        var root = new GameObject("CordeCloche", typeof(CapsuleCollider)).transform;
        root.SetParent(life);
        root.position = new Vector3(7.25f, 0, 17.7f);
        var col = root.GetComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1.6f, 0.3f);
        col.height = 2.2f;
        col.radius = 0.12f;
        root.gameObject.AddComponent<XRSimpleInteractable>();
        // Cloche suspendue a une potence de fer scellee dans le mur sud ; la corde pend du levier de la cloche.
        zone = root;
        var wallZ = 17f - root.position.z; // face interieure du mur sud, en local
        Box("Platine", new Vector3(0, 3.55f, wallZ + 0.02f), new Vector3(0.22f, 0.5f, 0.04f), iron, 1f, false);
        Box("Potence", new Vector3(0, 3.72f, wallZ / 2), new Vector3(0.06f, 0.06f, -wallZ), iron, 1f, false);
        Rod("Jambe", new Vector3(0, 3.38f, wallZ + 0.03f), new Vector3(0, 3.7f, -0.25f), 0.02f);
        var swing = new GameObject("Cloche").transform;
        swing.SetParent(root, false);
        swing.localPosition = new Vector3(0, 3.69f, 0);
        zone = swing;
        var robe = Frustum(0.16f, 0.075f, 0.26f, 14);
        Spawn("Robe", robe, new Vector3(0, -0.3f, 0), gold, false);
        Spawn("RobeDedans", Inside(robe), new Vector3(0, -0.3f, 0), gold, false);
        Spawn("Pince", Frustum(0.165f, 0.165f, 0.03f, 14), new Vector3(0, -0.3f, 0), gold, false);
        Sphere("Cerveau", new Vector3(0, -0.04f, 0), new Vector3(0.15f, 0.07f, 0.15f), gold);
        Sphere("Battant", new Vector3(0, -0.29f, 0), Vector3.one * 0.05f, iron);
        Box("Anse", new Vector3(0, 0, 0), new Vector3(0.05f, 0.06f, 0.05f), iron, 1f, false);
        Box("Levier", new Vector3(0, -0.02f, 0.15f), new Vector3(0.03f, 0.03f, 0.3f), wood, 1f, false);
        var rope = new GameObject("Corde").transform;
        rope.SetParent(root, false);
        rope.localPosition = new Vector3(0, 0, 0.3f); // sous le bout du levier
        zone = rope;
        Cylinder("Chanvre", new Vector3(0, 0.9f, 0), 0.018f, 2.78f, 6, wood, false);
        Cylinder("Poignee", new Vector3(0, 0.85f, 0), 0.04f, 0.35f, 8, red, false);
        Sphere("Noeud", new Vector3(0, 0.85f, 0), Vector3.one * 0.07f, wood);
        zone = root;
        var marker = Sphere("Lueur", new Vector3(0, 1.4f, 0.38f), Vector3.one * 0.05f, glassWarm);
        zone = previous;
        foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var bell = root.gameObject.AddComponent<BellRope>();
        bell.rope = rope;
        bell.swing = swing;
        bell.bell = Source("SonCloche", swing.position + Vector3.down * 0.2f, Clip("Ambiance/cloches"), 0.8f, 0.8f, 2, 30, root, false);
        var click = root.gameObject.AddComponent<ClickReaction>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(click.onClick, bell.Pull);

        // Musiciens de la tribune : on les applaudit, ils jouent avec plus d'entrain.
        var band = life.Find("Musiciens");
        if (band != null)
        {
            var cheer = band.gameObject.AddComponent<MusicianCheer>();
            cheer.players = band.GetComponentsInChildren<Sway>();
            foreach (var player in cheer.players)
            {
                var c = player.gameObject.AddComponent<CapsuleCollider>();
                c.center = new Vector3(0, 0.85f, 0);
                c.height = 1.7f;
                c.radius = 0.3f;
                player.gameObject.AddComponent<XRSimpleInteractable>();
                var applause = player.gameObject.AddComponent<ClickReaction>();
                UnityEditor.Events.UnityEventTools.AddPersistentListener(applause.onClick, cheer.Cheer);
            }
        }

        // Cheminee : on attise le feu.
        var hearth = new Vector3(-5.4f, 0.4f, 19.6f);
        var fire = new GameObject("FeuAAttiser", typeof(BoxCollider)).transform;
        fire.SetParent(life);
        fire.position = hearth;
        var box = fire.GetComponent<BoxCollider>();
        box.center = new Vector3(0.86f, 0.5f, 0);   // face avant a x = -4,48, devant BarriereAtre (-4,6)
        box.size = new Vector3(0.12f, 1.2f, 3.2f);
        fire.gameObject.AddComponent<XRSimpleInteractable>();
        var stoke = fire.gameObject.AddComponent<FireStoke>();
        stoke.flames = Nearest(Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None), hearth);
        stoke.light = Nearest(Object.FindObjectsByType<TorchFlicker>(FindObjectsSortMode.None), hearth + new Vector3(0.9f, 0.8f, 0));
        stoke.sound = Nearest(Object.FindObjectsByType<SoundGroup>(FindObjectsSortMode.None), hearth);
        stoke.sparks = Sparks(fire, stoke.flames);
        zone = fire;
        Sphere("Lueur", new Vector3(1.0f, 0.45f, 0), Vector3.one * 0.05f, glassWarm);
        zone = previous;
        var poke = fire.gameObject.AddComponent<ClickReaction>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(poke.onClick, stoke.Stoke);
    }

    static T Nearest<T>(T[] all, Vector3 p) where T : Component
        => all.OrderBy(c => (c.transform.position - p).sqrMagnitude).FirstOrDefault();

    /// Etincelles qui montent quand on attise le feu (emises seulement a la demande).
    static ParticleSystem Sparks(Transform parent, ParticleSystem flames)
    {
        var go = new GameObject("Etincelles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, -0.1f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 200;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.45f, 0.1f));
        main.gravityModifier = -0.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.4f;
        shape.rotation = new Vector3(-90, 0, 0);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (flames != null) r.sharedMaterial = flames.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }
}
