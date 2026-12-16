using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// Ajouts de la "nuit des ameliorations" : echo par piece, musique qui baisse quand on parle,
/// invites du banquet, points d'interet sources, devise sculptee, portail en realite mixte.
public static partial class PalaisBuilder
{
    [System.Serializable] class PoiData { public string id, text, text_en, note, note_en; }
    [System.Serializable] class Pois { public PoiData[] l; }

    /// Chaque piece sonne differemment : la cour s'ouvre, la salle resonne, la chapelle prolonge les sons.
    static void ReverbZones(Transform life)
    {
        var root = new GameObject("Acoustique").transform;
        root.SetParent(life);
        void Zone(string name, Vector3 c, float min, float max, AudioReverbPreset preset)
        {
            var z = new GameObject(name).AddComponent<AudioReverbZone>();
            z.transform.SetParent(root);
            z.transform.position = c;
            z.minDistance = min;
            z.maxDistance = max;
            z.reverbPreset = preset;
        }
        Zone("EchoCour", new Vector3(0, 3, 0), 8, 11, AudioReverbPreset.Alley);
        Zone("EchoSalle", new Vector3(0, 3, 19.6f), 5, 7.5f, AudioReverbPreset.Stoneroom);
        Zone("EchoChapelle", new Vector3(9.6f, 3, 22), 3, 5, AudioReverbPreset.Auditorium);
    }

    /// Invites attables (mise en scene) : ils discutent, rient et levent leur gobelet.
    static void Guests(Transform life)
    {
        var root = new GameObject("Invites").transform;
        root.SetParent(life);
        var previous = zone;
        var seats = new (float x, float z, bool west, Material robe, bool hennin)[]
        {
            (-0.05f, 16.0f, true, red, false), (-0.05f, 19.4f, true, slate, true), (-0.05f, 22.6f, true, blue, false),
            (2.45f, 17.4f, false, blue, true), (2.45f, 20.8f, false, red, false), (2.45f, 23.6f, false, slate, false),
        };
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(GuestModelPath);
        if (model != null)
        {
            int k = 0;
            foreach (var seat in seats)
                SeatedGuest(root, model, new Vector3(seat.x, 0, seat.z), seat.west ? Vector3.right : Vector3.left, 13.7f * ++k, k % 2 == 0 ? red : blue, k % 3 == 0);
            zone = previous;
            return;
        }
        int n = 0;
        foreach (var s in seats)
        {
            var fig = new GameObject("Invite").transform;
            fig.SetParent(root);
            fig.position = new Vector3(s.x, 0.5f, s.z);
            fig.rotation = Quaternion.LookRotation(s.west ? Vector3.right : Vector3.left);
            zone = fig;
            Sphere("Torse", new Vector3(0, 0.36f, 0), new Vector3(0.36f, 0.6f, 0.3f), s.robe);
            Sphere("Epaules", new Vector3(0, 0.56f, 0), new Vector3(0.42f, 0.16f, 0.28f), s.robe);
            Box("Genoux", new Vector3(0, 0.02f, 0.22f), new Vector3(0.34f, 0.16f, 0.42f), s.robe, 1f, false);
            var head = new GameObject("Tete").transform;
            head.SetParent(fig, false);
            head.localPosition = new Vector3(0, 0.68f, 0);
            zone = head;
            Sphere("Visage", new Vector3(0, 0.12f, 0), new Vector3(0.22f, 0.26f, 0.23f), linen);
            foreach (float sx in new[] { -0.04f, 0.04f })
                Sphere("Oeil", new Vector3(sx, 0.15f, 0.104f), new Vector3(0.028f, 0.02f, 0.014f), iron);
            if (s.hennin)
            {
                var h = Cone("Hennin", new Vector3(0, 0.2f, -0.03f), 0.1f, 0.55f, 10, linen);
                h.transform.localRotation = Quaternion.Euler(-25, 0, 0);
                Sphere("Bandeau", new Vector3(0, 0.22f, 0), new Vector3(0.24f, 0.06f, 0.24f), s.robe);
            }
            else
            {
                Sphere("Chaperon", new Vector3(0, 0.25f, -0.01f), new Vector3(0.28f, 0.14f, 0.28f), s.robe == red ? blue : red);
                Sphere("Bourrelet", new Vector3(0, 0.21f, 0), new Vector3(0.3f, 0.08f, 0.3f), s.robe == red ? blue : red);
            }
            zone = fig;
            var arm = new GameObject("Bras").transform;
            arm.SetParent(fig, false);
            arm.localPosition = new Vector3(0.19f, 0.52f, 0);
            arm.localRotation = Quaternion.Euler(-40, 0, 0);
            zone = arm;
            Cylinder("Manche", new Vector3(0, -0.46f, 0), 0.055f, 0.46f, 8, s.robe, false);
            Sphere("Main", new Vector3(0, -0.5f, 0), Vector3.one * 0.075f, linen);
            Cylinder("Gobelet", new Vector3(0, -0.53f, 0.05f), 0.035f, 0.12f, 8, gold, false);
            zone = fig;
            var idle = fig.gameObject.AddComponent<GuestIdle>();
            idle.head = head;
            idle.arm = arm;
            var so = new SerializedObject(idle);
            so.FindProperty("phase").floatValue = 13.7f * ++n;
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var r in fig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        zone = previous;
    }

    /// Convive low-poly (Asset Store : Low Poly Medieval Characters Lite, JustCreate), si le pack est importe.
    const string GuestModelPath = "Assets/JC_LP_MedievalCharacters_LITE/Prefabs/SM_MedievalMaleLite_01.prefab";

    /// Installe le personnage assis sur le banc : on oriente les os du squelette humanoide (pas d'animation dans le pack),
    /// puis on retire l'Animator pour que GuestIdle anime la tete et le bras qui trinque.
    static void SeatedGuest(Transform root, GameObject model, Vector3 seat, Vector3 facing, float phase, Material hatColor, bool tall)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Invite";
        var fig = go.transform;
        fig.localScale = Vector3.one * 0.92f;
        fig.SetPositionAndRotation(seat, Quaternion.LookRotation(facing));
        var an = go.GetComponent<Animator>();
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        var fwd = fig.forward; var right = fig.right;

        // Jambes : cuisses a l'horizontale vers la table, tibias a la verticale.
        foreach (var (up, low, foot) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                                               (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
        {
            Aim(B(up), B(low), (fwd - Vector3.up * 0.05f).normalized);
            Aim(B(low), B(foot), (-Vector3.up + fwd * 0.08f).normalized);
        }
        // Bras gauche le long du corps, avant-bras pose vers la table ; bras droit plie, la main tient le gobelet.
        // L'avant-bras gauche repose sur la nappe ; le droit se leve, gobelet au-dessus de la table.
        Aim(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), (-Vector3.up + fwd * 0.55f - right * 0.1f).normalized);
        Aim(B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), (fwd + Vector3.up * 0.12f + right * 0.25f).normalized);
        Aim(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), (-Vector3.up + fwd * 0.45f + right * 0.1f).normalized);
        Aim(B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), (fwd * 0.65f + Vector3.up * 0.75f).normalized);

        // Les hanches sur le banc (dessus a 0,5 m), legerement en arriere du bord.
        var hips = B(HumanBodyBones.Hips);
        var target = seat + Vector3.up * 0.6f;
        fig.position += target - hips.position;

        // Gobelet dans la main droite.
        var hand = B(HumanBodyBones.RightHand);
        var previous = zone;
        zone = hand;
        var cup = Cylinder("Gobelet", Vector3.zero, 0.035f, 0.12f, 8, gold, false);
        // Le gobelet est contre la paume, pas au centre de la main (les doigts le traversaient).
        var mid = B(HumanBodyBones.RightMiddleProximal);
        var ix = B(HumanBodyBones.RightIndexProximal);
        var lit = B(HumanBodyBones.RightLittleProximal);
        var th = B(HumanBodyBones.RightThumbIntermediate);
        var palm = mid != null ? (hand.position + mid.position) / 2 : hand.position;
        var n = (mid != null && ix != null && lit != null)
            ? Vector3.Cross(ix.position - lit.position, mid.position - hand.position).normalized : -right;
        if (th != null && Vector3.Dot(n, th.position - hand.position) < 0) n = -n;
        cup.transform.position = palm + n * 0.05f - Vector3.up * 0.05f;
        cup.transform.rotation = Quaternion.identity;
        cup.transform.localScale = Vector3.one / 0.92f;
        zone = previous;

        var head = B(HumanBodyBones.Head);
        var arm = B(HumanBodyBones.RightUpperArm);
        Recolor(go, GuestCloth[Mathf.RoundToInt(phase / 13.7f) % GuestCloth.Length]);

        // Chaperon de couleur (coiffe des bourgeois et des nobles vers 1450), attache a la tete pour suivre ses mouvements.
        var top = head.position + Vector3.up * 0.16f;
        var hat = new GameObject("Chaperon").transform;
        hat.SetParent(head, false);
        hat.SetPositionAndRotation(top, fig.rotation);
        hat.localScale = Vector3.one / 0.92f;
        zone = hat;
        Sphere("Bourrelet", new Vector3(0, 0, -0.01f), new Vector3(0.29f, 0.08f, 0.3f), hatColor);
        // Calotte souple qui retombe sur le cote (la "patte" du chaperon), pas une coiffe rigide.
        var crown = Sphere("Calotte", new Vector3(0.03f, 0.04f, -0.02f), new Vector3(0.27f, 0.1f, 0.26f), hatColor);
        crown.transform.localRotation = Quaternion.Euler(0, 0, -12);
        var flap = Sphere("Patte", new Vector3(0.13f, -0.02f, -0.03f), new Vector3(0.1f, 0.16f, 0.2f), hatColor);
        flap.transform.localRotation = Quaternion.Euler(0, 0, 25);
        if (tall)
        {
            // Cornette : longue bande d'etoffe qui pend dans le dos.
            var tail = Box("Cornette", new Vector3(-0.04f, -0.2f, -0.15f), new Vector3(0.07f, 0.36f, 0.03f), hatColor, 0, false);
            tail.transform.localRotation = Quaternion.Euler(-12, 0, 6);
        }
        zone = previous;
        Object.DestroyImmediate(an);
        var idle = go.AddComponent<GuestIdle>();
        idle.head = head;
        idle.arm = arm;
        var so = new SerializedObject(idle);
        so.FindProperty("phase").floatValue = phase;
        so.FindProperty("armAxis").vector3Value = arm.InverseTransformDirection(right);
        so.FindProperty("headAxis").vector3Value = head.InverseTransformDirection(Vector3.up);
        so.FindProperty("nodAxis").vector3Value = head.InverseTransformDirection(right);
        so.ApplyModifiedPropertiesWithoutUndo();
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (r is SkinnedMeshRenderer sk) { sk.updateWhenOffscreen = false; sk.quality = SkinQuality.Bone2; }
        }
    }

    /// Teintes de drap courantes vers 1450 (cases de la palette du personnage, en UV) :
    /// vermillon, bleu de guede, vert, bordeaux, violet, bleu profond, ocre.
    static readonly Vector2[] GuestCloth =
    {
        new(0.367f, 0.5f), new(0.367f, 0.633f), new(0.7f, 0.7f), new(0.7f, 0.3f),
        new(0.7f, 0.367f), new(0.7f, 0.633f), new(0.367f, 0.567f),
    };
    static Texture2D guestPalette;

    /// Change la couleur du pourpoint : la texture est une palette, on deplace les UV de la case
    /// gris-bleu fonce (#26303D) du buste vers une autre case. La peau et les lacets ne bougent pas.
    static void Recolor(GameObject guest, Vector2 target)
    {
        if (guestPalette == null)
        {
            guestPalette = new Texture2D(2, 2);
            guestPalette.LoadImage(File.ReadAllBytes("Assets/JC_LP_MedievalCharacters_LITE/Textures/T_MedievalCharactersLite_01.png"));
        }
        var shirt = new Color(0x26 / 255f, 0x30 / 255f, 0x3D / 255f);
        foreach (var r in guest.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!r.name.Contains("Body") || r.name.Contains("Head")) continue;
            var mesh = Object.Instantiate(r.sharedMesh);
            mesh.name = r.sharedMesh.name + "_Teint";
            var uv = mesh.uv;
            for (int i = 0; i < uv.Length; i++)
            {
                var c = guestPalette.GetPixelBilinear(uv[i].x, uv[i].y);
                if (Mathf.Abs(c.r - shirt.r) + Mathf.Abs(c.g - shirt.g) + Mathf.Abs(c.b - shirt.b) < 0.12f) uv[i] = target;
            }
            mesh.uv = uv;
            r.sharedMesh = mesh;
        }
    }

    /// Tourne un os pour que la direction os -> os enfant pointe vers dir (espace monde).
    static void Aim(Transform bone, Transform child, Vector3 dir)
    {
        if (bone == null || child == null) return;
        bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir) * bone.rotation;
    }

    /// La devise sculptee au-dessus de la porte de la cour.
    static void MottoCarving(Transform life)
    {
        var go = new GameObject("Devise", typeof(TextMeshPro));
        go.transform.SetParent(life);
        go.transform.position = new Vector3(0, 4.36f, 10.985f); // sur la face du linteau (11,0), dans l'arc de pierre, sous la banniere (4,85)
        var t = go.GetComponent<TextMeshPro>();
        t.text = "A VAILLANS CUERS\nRIENS IMPOSSIBLE";
        t.fontSize = 1.7f;
        t.characterSpacing = 4;
        t.lineSpacing = -10;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Palette.Gold;
        t.rectTransform.sizeDelta = new Vector2(2.0f, 0.56f);
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// Details a viser : un point dore pulse, la gachette fait parler Jacques Coeur (textes sources, Docs/pois.json).
    static void PointsOfInterest(Transform life, VisitGuide guide, Transform head)
    {
        var root = new GameObject("PointsInteret").transform;
        root.SetParent(life);
        var data = JsonUtility.FromJson<Pois>("{\"l\":" + File.ReadAllText("Docs/pois.json") + "}").l.ToDictionary(p => p.id);
        // Le panneau a lire s'ouvre a hauteur des yeux, a cote de ce dont parle Jacques Coeur.
        var places = new (string id, Vector3 center, Vector3 size, Vector3 marker, Vector3 panel, string fr, string en)[]
        {
            ("p1_devise", new Vector3(0, 4.36f, 10.93f), new Vector3(2.0f, 0.6f, 0.12f), new Vector3(1.02f, 4.36f, 10.93f),
                new Vector3(2.3f, 1.9f, 9.6f), "La devise", "The motto"),
            ("p2_cheminee", new Vector3(-4.85f, 2.9f, 19.6f), new Vector3(0.4f, 1.3f, 4.6f), new Vector3(-4.6f, 2.85f, 19.6f),
                new Vector3(-4.3f, 1.6f, 22.4f), "La cheminée", "The fireplace"),
            ("p3_tribune", new Vector3(0, 4.85f, 13.15f), new Vector3(6f, 1.1f, 0.4f), new Vector3(0, 5.55f, 13.25f),
                new Vector3(2.4f, 2.1f, 14.6f), "La tribune des musiciens", "The minstrels' gallery"),
            ("p4_anges", new Vector3(9.6f, 5.9f, 22f), new Vector3(5.6f, 2.6f, 9.6f), new Vector3(9.6f, 5.1f, 24.6f),
                new Vector3(9.6f, 1.7f, 23.2f), "Les anges de la voûte", "The vault angels"),
        };
        var previous = zone;
        foreach (var p in places)
        {
            var d = data[p.id];
            var go = new GameObject("Point_" + p.id, typeof(BoxCollider));
            go.transform.SetParent(root);
            go.transform.position = p.center;
            go.GetComponent<BoxCollider>().size = p.size;
            go.AddComponent<XRSimpleInteractable>();
            zone = root;
            var marker = Sphere("Lueur", p.marker, Vector3.one * 0.07f, glassWarm);
            marker.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var poi = go.AddComponent<PointOfInterest>();
            poi.guide = guide;
            poi.marker = marker.transform;
            poi.line = new VisitGuide.Line
            {
                clip = Clip("Voix/" + p.id),
                clipEn = OptionalClip("Voix/" + p.id + "_en"),
                text = string.IsNullOrEmpty(d.note) ? d.text : d.text + " " + d.note,
                textEn = string.IsNullOrEmpty(d.note_en) ? d.text_en : d.text_en + " " + d.note_en,
            };
            var bubble = Bubble("Bulle_" + p.id, root, p.panel, 640, 400, head);
            bubble.titleFr = p.fr; bubble.titleEn = p.en;
            bubble.creditFr = "Jacques Cœur raconte"; bubble.creditEn = "Jacques Cœur tells";
            bubble.bodyFr = poi.line.text; bubble.bodyEn = poi.line.textEn;
            poi.bubble = bubble;
        }
        zone = previous;
    }

    /// Ouverture en realite mixte : portail dore ouvert sur la nuit etoilee de 1450.
    static void Portal(Unity.XR.CoreUtils.XROrigin rig)
    {
        var root = new GameObject("Portail").transform;
        var previous = zone;
        zone = root;
        const int n = 40;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            var seg = Box("Anneau", new Vector3(Mathf.Cos(a) * 0.9f, Mathf.Sin(a) * 1.125f, 0), new Vector3(0.07f, 0.19f, 0.07f), gold, 1f, false);
            seg.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
        }
        Sphere("NuitDe1450", Vector3.zero, new Vector3(1.76f, 2.2f, 0.02f), vault);
        foreach (var (text, y, size) in new[] { ("Nuit de 1450", 1.45f, 1.6f), ("Avance dans le portail  ·  Step through the portal", -1.42f, 0.7f) })
        {
            var go = new GameObject("Texte", typeof(TextMeshPro));
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, y, 0);
            var t = go.GetComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Palette.Gold;
            t.rectTransform.sizeDelta = new Vector2(3.5f, 0.5f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
        zone = previous;
        foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var session = new GameObject("AR Session").AddComponent<ARSession>();
        session.enabled = false;
        var cam = rig.Camera;
        var arCam = cam.gameObject.AddComponent<ARCameraManager>();
        arCam.enabled = false;

        var intro = new GameObject("OuverturePortail").AddComponent<PortalIntro>();
        intro.cam = cam;
        intro.portal = root;
        intro.session = session;
        intro.passthrough = arCam;
        var floor = new GameObject("SolPiece", typeof(BoxCollider)).GetComponent<BoxCollider>();
        floor.transform.SetParent(intro.transform);
        floor.transform.position = new Vector3(0, -0.05f, 0);
        floor.size = new Vector3(60, 0.1f, 60);
        floor.enabled = false;
        intro.roomFloor = floor;
        intro.palace = new[] { "Cour", "SalleDesFestins", "Chapelle", "Ciel", "Vie" }.Select(GameObject.Find).ToArray();
        intro.sound = Source("SonPortail", Vector3.zero, Clip("Ambiance/cloches"), 0.6f, 0, 1, 10, intro.transform, false);
    }
}
