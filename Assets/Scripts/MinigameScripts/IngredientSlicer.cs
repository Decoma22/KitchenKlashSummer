using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IngredientSlicer : MonoBehaviour
{
    [SerializeField] private Material capMaterial;
    [SerializeField] private float seperationGap = 0.02f;

    private Transform root;
    private Transform Root => root != null ? root : transform;

    private struct Vert
    {
        public Vector3 p;
        public Vector3 n;
        public Vector2 uv;
    }

    private class MeshSide
    {
        public List<Vector3> verts = new List<Vector3>();
        public List<Vector3> normals = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<int>[] tris;

        public MeshSide(int submeshCount)
        {
            tris = new List<int>[submeshCount];
            for (int i = 0; i < submeshCount; i++) tris[i] = new List<int>();
        }

        public void AddTri(int sub, Vert a, Vert b, Vert c)
        {
            int start = verts.Count;
            addVert(a);
            addVert(b);
            addVert(c);
            tris[sub].Add(start);
            tris[sub].Add(start + 1);
            tris[sub].Add(start + 2);
        }

        private void addVert(Vert v)
        {
            verts.Add(v.p);
            normals.Add(v.n);
            uvs.Add(v.uv);
        }

    }
    public bool Slice(Vector3 worldPoint, Vector3 worldNormal, out GameObject positivePiece, out GameObject negativePiece)
    {
        positivePiece = null;
        negativePiece = null;

        MeshFilter mf = GetComponent<MeshFilter>();
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mf == null || mr == null || mf.sharedMesh == null)
        {
            Debug.LogError("IngredientSlicer missing meshfilter or meshRednerer", this);
            return false;
        }
        Mesh src = mf.sharedMesh;
        if (!src.isReadable)
        {
            Debug.LogError("Mesh is not readable");
            return false;
        }
        Vector3 p = transform.InverseTransformPoint(worldPoint);
        Vector3 n = transform.InverseTransformDirection(worldNormal).normalized;

        Vector3[] srcVerts = src.vertices;
        Vector3[] srcNormals = src.normals;
        Vector2[] srcUvs = src.uv;
        bool hasNormals = srcNormals.Length == srcVerts.Length;
        bool hasUvs = srcUvs.Length == srcVerts.Length;

        int subCount = src.subMeshCount;
        int capSub = subCount;
        MeshSide pos = new MeshSide(subCount + 1);
        MeshSide neg = new MeshSide(subCount + 1);
        List<Vector3> cutPoints = new List<Vector3>();

        for (int s = 0; s < subCount; s++)
        {
            int[] t = src.GetTriangles(s);
            for (int i = 0; i < t.Length; i+=3)
            {
                Vert[] tv = new Vert[3];
                float[] d = new float[3];
                bool[] side = new bool[3];
                for (int k = 0; k < 3; k++)
                {
                    int idx = t[i + k];
                    tv[k].p = srcVerts[idx];
                    tv[k].n = hasNormals ? srcNormals[idx] : Vector3.up;
                    tv[k].uv = hasUvs ? srcUvs[idx] : Vector2.zero;
                    d[k] = Vector3.Dot(n, tv[k].p - p);
                    side[k] = d[k] >= 0f;
                }
                if (side[0] == side[1] && side[1] == side[2])
                {
                    (side[0] ? pos : neg).AddTri(s, tv[0], tv[1], tv[2]);
                    continue;
                }

                int alone = (side[0] != side[1] && side[0] != side[2]) ? 0 : (side[1] != side[0] && side[1] != side[2]) ? 1 : 2;
                Vert v0 = tv[alone];
                Vert v1 = tv[(alone + 1) % 3];
                Vert v2 = tv[(alone + 2) % 3];
                float d0 = d[alone];
                float d1 = d[(alone + 1) % 3];
                float d2 = d[(alone + 2) % 3];
                Vert i01 = LerpVert(v0, v1, d0 / (d0 - d1));
                Vert i02 = LerpVert(v0, v2, d0 / (d0 - d2));

                MeshSide aloneSide = side[alone] ? pos : neg;
                MeshSide otherSide = side[alone] ? neg : pos;

                aloneSide.AddTri(s, v0, i01, i02);
                otherSide.AddTri(s, v1, v2, i02);
                otherSide.AddTri(s, v1, i02, i01);

                cutPoints.Add(i01.p);
                cutPoints.Add(i02.p);

            }
        }
        if (cutPoints.Count == 0)
        {
            Debug.LogWarning("Slice plane did not hit", this);
            return false;
        }
        Vector3 center = Vector3.zero;
        foreach (Vector3 cp in cutPoints) center += cp;
        center /= cutPoints.Count;

        Vector3 u = Vector3.Cross(n, Vector3.up);
        if (u.sqrMagnitude < 0.001f) u = Vector3.Cross(n, Vector3.right);
        u.Normalize();
        Vector3 w = Vector3.Cross(n, u);
        for (int i = 0; i < cutPoints.Count; i+=2)
        {
            AddCapTri(pos, capSub, center, cutPoints[i], cutPoints[i + 1], -n, u, w);
            AddCapTri(neg, capSub, center, cutPoints[i], cutPoints[i + 1], n, u, w);
        }

        Material[] oldMats = mr.sharedMaterials;
        Material[] newMats = new Material[subCount + 1];
        for (int i = 0; i < subCount;i++) newMats[i] = oldMats[Mathf.Min(i, oldMats.Length - 1)];
        newMats[capSub] = capMaterial != null ? capMaterial : oldMats[0];

        Vector3 localPush = n * (seperationGap * 0.5f / Mathf.Max(0.0001f, transform.lossyScale.x));

        GameObject piece = new GameObject(Root.name + "_piece");
        piece.layer = gameObject.layer;
        Transform pieceT = piece.transform;
        pieceT.SetParent(Root, false);
        if (transform != Root)
        {
            pieceT.localPosition = transform.localPosition;
            pieceT.localRotation = transform.localRotation;
            pieceT.localScale = transform.localScale;
        }
        piece.AddComponent<MeshFilter>().sharedMesh = BuildMesh(neg, "SliceNeg", -localPush);
        MeshRenderer pieceRenderer = piece.AddComponent<MeshRenderer>();
        pieceRenderer.sharedMaterials = newMats;
        pieceRenderer.shadowCastingMode = mr.shadowCastingMode;
        pieceRenderer.receiveShadows = mr.receiveShadows;

        IngredientSlicer pieceSlicer = piece.AddComponent<IngredientSlicer>();
        pieceSlicer.capMaterial = capMaterial;
        pieceSlicer.seperationGap = seperationGap;
        pieceSlicer.root = Root;

        mf.sharedMesh = BuildMesh(pos, "SlicePos", localPush);
        mr.sharedMaterials = newMats;

        positivePiece = gameObject;
        negativePiece = piece;
        return true;
    }

    private static Vert LerpVert(Vert a, Vert b, float t)
    {
        Vert v;
        v.p = Vector3.Lerp(a.p, b.p, t);
        v.n = Vector3.Lerp(a.n, b.n, t).normalized;
        v.uv = Vector2.Lerp(a.uv, b.uv, t);
        return v;
    }
    private static void AddCapTri(MeshSide side, int sub, Vector3 center, Vector3 a, Vector3 b, Vector3 normal, Vector3 u, Vector3 w)
    {
        Vector3 cross = Vector3.Cross(a - center, b - center);
        if (cross.sqrMagnitude < 1e-12f) return;
        if (Vector3.Dot(cross, normal) < 0f)
        {
            Vector3 tmp = a;
            a = b;
            b = tmp;
        }
        side.AddTri(sub, CapVert(center, center, normal, u, w), CapVert(a, center, normal, u, w), CapVert(b, center, normal, u, w));
    }

    private static Vert CapVert(Vector3 point, Vector3 center, Vector3 normal, Vector3 u, Vector3 w)
    {
        Vert v;
        v.p = point;
        v.n = normal;
        v.uv = new Vector2(Vector3.Dot(point - center, u), Vector3.Dot(point - center, w)) + new Vector2(0.5f, 0.5f);
        return v;
    }

    private static Mesh BuildMesh(MeshSide s, string meshName, Vector3 offset)
    {
        Mesh m = new Mesh();
        m.name = meshName;
        m.indexFormat = s.verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        
        List<Vector3> shifted = new List<Vector3>(s.verts.Count);
        foreach (Vector3 v in s.verts) shifted.Add(v + offset);

        m.SetVertices(shifted);
        m.SetNormals(s.normals);
        m.SetUVs(0, s.uvs);
        m.subMeshCount = s.tris.Length;
        for (int i = 0; i < s.tris.Length; i++) m.SetTriangles(s.tris[i], i);
        m.RecalculateBounds();
        return m;
    }

    [ContextMenu("Test Slice Down The Middle")]
    private void TestSlice()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Enter play mode", this);
            return;
        }
        Slice(GetComponent<Renderer>().bounds.center, transform.right, out _, out _);
    }
}
