using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PalaisBuilder
{
    static GameObject Spawn(string name, Mesh mesh, Vector3 localPos, Material m, bool collider)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(zone, false);
        go.transform.localPosition = localPos;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (collider) go.AddComponent<BoxCollider>();
        return go;
    }

    static void Quad(List<Vector3> v, List<Vector2> u, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        int n = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        u.Add(ua); u.Add(ub); u.Add(uc); u.Add(ud);
        t.Add(n); t.Add(n + 1); t.Add(n + 2);
        t.Add(n); t.Add(n + 2); t.Add(n + 3);
    }

    static Mesh Finish(List<Vector3> v, List<Vector2> u, List<int> t)
    {
        var mesh = new Mesh();
        if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(v);
        mesh.SetUVs(0, u);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// Boite avec UV en metres / tile. tile = 0 : la texture couvre chaque face une fois.
    static GameObject Box(string name, Vector3 pos, Vector3 size, Material m, float tile = 1f,
        bool collider = true, float yaw = 0)
    {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        var h = size / 2;
        void Face(Vector3 normal, Vector3 right, Vector3 up)
        {
            var c = Vector3.Scale(normal, h);
            var r = Vector3.Scale(right, h);
            var p = Vector3.Scale(up, h);
            float w = tile > 0 ? r.magnitude * 2 / tile : 1;
            float ht = tile > 0 ? p.magnitude * 2 / tile : 1;
            Quad(v, u, t, c - r - p, c - r + p, c + r + p, c + r - p,
                new Vector2(0, 0), new Vector2(0, ht), new Vector2(w, ht), new Vector2(w, 0));
        }
        Face(Vector3.back, Vector3.right, Vector3.up);
        Face(Vector3.forward, Vector3.left, Vector3.up);
        Face(Vector3.left, Vector3.back, Vector3.up);
        Face(Vector3.right, Vector3.forward, Vector3.up);
        Face(Vector3.up, Vector3.right, Vector3.forward);
        Face(Vector3.down, Vector3.right, Vector3.back);
        var go = Spawn(name, Finish(v, u, t), pos, m, collider);
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return go;
    }

    static GameObject Cylinder(string name, Vector3 basePos, float r, float h, int seg, Material m, bool collider = true)
        => Spawn(name, Frustum(r, r, h, seg), basePos, m, collider);

    static GameObject Cone(string name, Vector3 basePos, float r, float h, int seg, Material m)
        => Spawn(name, Frustum(r, 0, h, seg), basePos, m, false);

    /// Meme forme, faces retournees vers l'interieur : pour une piece creuse vue de l'interieur (cloche).
    static Mesh Inside(Mesh m)
    {
        var c = Object.Instantiate(m);
        c.name = m.name + "_Dedans";
        var t = c.triangles;
        for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        c.triangles = t;
        var n = c.normals;
        for (int i = 0; i < n.Length; i++) n[i] = -n[i];
        c.normals = n;
        return c;
    }

    /// Cylindre ferme aux deux bouts (buches) : le cylindre ordinaire n'a pas de fond.
    static Mesh Log(float r, float h, int seg)
    {
        var src = Frustum(r, r, h, seg);
        var v = new List<Vector3>(src.vertices); var u = new List<Vector2>(src.uv);
        var n = new List<Vector3>(src.normals); var t = new List<int>(src.triangles);
        int c = v.Count;
        v.Add(Vector3.zero); u.Add(new Vector2(0.5f, 0.5f)); n.Add(Vector3.down);
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2 / seg;
            v.Add(new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r));
            u.Add(new Vector2(0.5f + Mathf.Sin(a) * 0.5f, 0.5f + Mathf.Cos(a) * 0.5f));
            n.Add(Vector3.down);
        }
        for (int i = 0; i < seg; i++) t.AddRange(new[] { c, c + 2 + i, c + 1 + i });
        var m = new Mesh { name = "Buche" };
        m.SetVertices(v); m.SetUVs(0, u); m.SetNormals(n); m.SetTriangles(t, 0);
        m.RecalculateBounds(); m.RecalculateTangents();
        return m;
    }

    static Mesh Frustum(float r0, float r1, float h, int seg)
    {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        float around = Mathf.Max(1, Mathf.Round(2 * Mathf.PI * r0 / 2f));
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
            var d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0));
            var d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1));
            float u0 = around * i / seg, u1 = around * (i + 1) / seg;
            var up = Vector3.up * h;
            Quad(v, u, t, d1 * r0, d1 * r1 + up, d0 * r1 + up, d0 * r0,
                new Vector2(u1, 0), new Vector2(u1, h / 2), new Vector2(u0, h / 2), new Vector2(u0, 0));
            if (r1 > 0)
                Quad(v, u, t, up, d0 * r1 + up, d1 * r1 + up, up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        }
        return Finish(v, u, t);
    }

    static Mesh sphereMesh;
    static GameObject Sphere(string name, Vector3 pos, Vector3 size, Material m)
    {
        if (sphereMesh == null) sphereMesh = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        var go = Spawn(name, sphereMesh, pos, m, false);
        go.transform.localScale = size;
        return go;
    }

    /// Fronton triangulaire (gable), faces vers -z et +z.
    static void Prism(string name, Vector3 basePos, float w, float d, float h, Material m)
    {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        Vector3 a = new(-w / 2, 0, -d / 2), b = new(0, h, -d / 2), c = new(w / 2, 0, -d / 2), o = new(0, 0, d);
        Quad(v, u, t, a, b, c, c, Vector2.zero, new Vector2(.5f, 1), Vector2.right, Vector2.right);
        Quad(v, u, t, c + o, b + o, a + o, a + o, Vector2.zero, new Vector2(.5f, 1), Vector2.right, Vector2.right);
        Quad(v, u, t, a + o, b + o, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        Quad(v, u, t, c, b, b + o, c + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        Spawn(name, Finish(v, u, t), basePos, m, false);
    }

    /// Haut toit d'ardoise a deux pans, faitage selon x.
    static void Roof(Vector3 basePos, float w, float d, float h)
    {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        float x = w / 2, z = d / 2, s = Mathf.Sqrt(z * z + h * h);
        Vector3 a = new(-x, 0, -z), b = new(x, 0, -z), c = new(x, 0, z), e = new(-x, 0, z), l = new(-x, h, 0), r = new(x, h, 0);
        Quad(v, u, t, a, l, r, b, Vector2.zero, new Vector2(0, s / 1.5f), new Vector2(w / 1.5f, s / 1.5f), new Vector2(w / 1.5f, 0));
        Quad(v, u, t, c, r, l, e, Vector2.zero, new Vector2(0, s / 1.5f), new Vector2(w / 1.5f, s / 1.5f), new Vector2(w / 1.5f, 0));
        Quad(v, u, t, e, l, a, a, Vector2.zero, Vector2.up, Vector2.right, Vector2.right);
        Quad(v, u, t, b, r, c, c, Vector2.zero, Vector2.up, Vector2.right, Vector2.right);
        Spawn("Toit", Finish(v, u, t), basePos, slate, false);
        Box("Faitage", basePos + Vector3.up * h, new Vector3(w, 0.1f, 0.1f), gold, 1f, false);
    }

    /// Arc brise : deux montants virtuels jusqu'a "spring", puis deux arcs qui se rejoignent.
    static void PointedArch(Vector3 basePos, float half, float spring, float yaw, Material m, float thick = 0.2f)
    {
        var q = Quaternion.Euler(0, yaw, 0);
        foreach (float s in new[] { -1f, 1f })
        {
            Box("Montant", basePos + q * new Vector3(s * half, spring / 2, 0), new Vector3(thick, spring, thick), m, 1f, false, yaw);
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                Vector3 P(int k)
                {
                    float a = k / (float)n * Mathf.PI / 3f;
                    float x = -half + 2 * half * Mathf.Cos(a);
                    return new Vector3(s * x, spring + 2 * half * Mathf.Sin(a), 0);
                }
                var p0 = P(i); var p1 = P(i + 1);
                var go = Box("Claveau", Vector3.zero, new Vector3((p1 - p0).magnitude + thick * 0.4f, thick, thick), m, 1f, false);
                var dir = p1 - p0;
                go.transform.localPosition = basePos + q * ((p0 + p1) / 2);
                go.transform.localRotation = q * Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }
        }
    }

    static Vector2 VaultPoint(float half, float k)
    {
        // k de 0 (naissance gauche) a 1 (naissance droite)
        float side = k < 0.5f ? -1 : 1;
        float a = (k < 0.5f ? k * 2 : (1 - k) * 2) * Mathf.PI / 3f;
        float x = -half + 2 * half * Mathf.Cos(a);
        return new Vector2(side * x, 2 * half * Mathf.Sin(a) * 0.62f);
    }

    /// Voute en berceau brise, peinte de bleu et d'etoiles (visible de dessous).
    static void Vault(Vector3 pos, float half, float len)
    {
        var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        const int n = 16;
        for (int i = 0; i < n; i++)
        {
            float k0 = i / (float)n, k1 = (i + 1) / (float)n;
            var p = VaultPoint(half, k0); var r = VaultPoint(half, k1);
            Vector3 a = new(p.x, p.y, -len / 2), b = new(r.x, r.y, -len / 2), c = new(r.x, r.y, len / 2), d = new(p.x, p.y, len / 2);
            Quad(v, u, t, a, d, c, b, new Vector2(k0 * 3, 0), new Vector2(k0 * 3, len / 2.5f), new Vector2(k1 * 3, len / 2.5f), new Vector2(k1 * 3, 0));
            Quad(v, u, t, a, b, c, d, new Vector2(k0, 0), new Vector2(k1, 0), new Vector2(k1, 1), new Vector2(k0, 1));
        }
        Spawn("Voute", Finish(v, u, t), pos, vault, false);
    }

    static void Rib(Vector3 pos, float half)
    {
        const int n = 16;
        for (int i = 0; i < n; i++)
        {
            Vector2 p = VaultPoint(half, i / (float)n), r = VaultPoint(half, (i + 1) / (float)n);
            var d = r - p;
            var go = Box("Nervure", pos + (Vector3)((p + r) / 2), new Vector3(d.magnitude + 0.04f, 0.12f, 0.16f), gold, 1f, false);
            go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
    }

    /// Fusionne les maillages d'une zone par materiau (peu de draw calls pour le Quest).
    /// Les objets porteurs de collisionneurs gardent leur BoxCollider.
    static void Combine(Transform root)
    {
        var filters = root.GetComponentsInChildren<MeshFilter>();
        var groups = filters.GroupBy(f => f.GetComponent<MeshRenderer>().sharedMaterial).ToList();
        foreach (var g in groups)
        {
            var parts = g.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = f.transform.localToWorldMatrix }).ToArray();
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = root.name + "_" + g.Key.name };
            mesh.CombineMeshes(parts, true, true);
            mesh.RecalculateBounds();
            // Eclairage precalcule : la pierre, le bois et les vitraux recoivent une lightmap.
            bool baked = root.name != "Ciel" && g.Key != flame && g.Key != fire && g.Key != star && g.Key != moon;
            if (baked) Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh, Root + "/Meshes/" + mesh.name + ".asset");
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = g.Key;
            if (g.Key == flame || g.Key == fire || g.Key == star || g.Key == moon || g.Key == glassWarm) mr.shadowCastingMode = ShadowCastingMode.Off;
            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (baked)
            {
                flags |= StaticEditorFlags.ContributeGI;
                mr.receiveGI = ReceiveGI.Lightmaps;
            }
            GameObjectUtility.SetStaticEditorFlags(go, flags);
        }
        // La geometrie source est remplacee ; on ne garde que les collisionneurs.
        foreach (var f in filters)
        {
            var go = f.gameObject;
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(f);
        }
        foreach (var tr in root.GetComponentsInChildren<Transform>().Reverse())
            if (tr != root && tr.childCount == 0 && tr.GetComponents<Component>().Length == 1)
                Object.DestroyImmediate(tr.gameObject);
    }
}
