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

    /// La devise sculptee au-dessus de la porte de la cour.
    static void MottoCarving(Transform life)
    {
        var go = new GameObject("Devise", typeof(TextMeshPro));
        go.transform.SetParent(life);
        go.transform.position = new Vector3(0, 3.78f, 10.9f);
        var t = go.GetComponent<TextMeshPro>();
        t.text = "A VAILLANS CUERS RIENS IMPOSSIBLE";
        t.fontSize = 2.2f;
        t.characterSpacing = 6;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Palette.Gold;
        t.rectTransform.sizeDelta = new Vector2(3.6f, 0.4f);
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// Details a viser : un point dore pulse, la gachette fait parler Jacques Coeur (textes sources, Docs/pois.json).
    static void PointsOfInterest(Transform life, VisitGuide guide)
    {
        var root = new GameObject("PointsInteret").transform;
        root.SetParent(life);
        var data = JsonUtility.FromJson<Pois>("{\"l\":" + File.ReadAllText("Docs/pois.json") + "}").l.ToDictionary(p => p.id);
        var places = new (string id, Vector3 center, Vector3 size, Vector3 marker)[]
        {
            ("p1_devise", new Vector3(0, 3.78f, 10.8f), new Vector3(3.6f, 0.5f, 0.3f), new Vector3(2.0f, 3.78f, 10.8f)),
            ("p2_cheminee", new Vector3(-4.85f, 2.9f, 19.6f), new Vector3(0.4f, 1.3f, 4.6f), new Vector3(-4.6f, 2.85f, 19.6f)),
            ("p3_tribune", new Vector3(0, 4.85f, 13.15f), new Vector3(6f, 1.1f, 0.4f), new Vector3(0, 5.55f, 13.25f)),
            ("p4_anges", new Vector3(9.6f, 5.9f, 22f), new Vector3(5.6f, 2.6f, 9.6f), new Vector3(9.6f, 5.1f, 24.6f)),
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
