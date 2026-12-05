using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Potential field falloff used to blend metaballs.</summary>
public enum PotentialFunction
{
    InverseDistance, // original: radius / distance
    InverseSquare,   // radius^2 / distance^2
    Gaussian         // exp(-d^2 / 2r^2)
}

/// <summary>A single moving metaball: centre, radius and velocity direction.</summary>
[Serializable]
public class Metaball
{
    public Vector3 center;
    public float radius;
    public Vector3 direction;
}

/// <summary>
/// CPU metaball engine ported from the original C++ MFC demo:
/// sample a scalar field on a 3D grid, then extract the isosurface with
/// Marching Cubes (Paul Bourke tables, same as the original MarchingCubes.cpp).
/// </summary>
public class MetaballSystem : MonoBehaviour
{
    [Header("Sampling grid")]
    public int gridSize = 20;          // samples per axis (original: 20)
    public float spacing = 0.1f;       // world distance between samples
    public float worldMin = -1.0f;     // world coordinate of grid index 0

    [Header("Isosurface")]
    [Range(0.01f, 3f)] public float isoLevel = 0.3f;
    public PotentialFunction potential = PotentialFunction.InverseDistance;

    [Header("Motion")]
    public float speed = 0.6f;         // world units / second
    public int maxBalls = 24;

    public IReadOnlyList<Metaball> Balls => balls;
    public int TriangleCount => tris.Count / 3;

    private readonly List<Metaball> balls = new List<Metaball>();
    private float[] field;
    private Vector3[] gridPoints;

    private Mesh surfaceMesh;
    private readonly List<Vector3> verts = new List<Vector3>(12000);
    private readonly List<int> tris = new List<int>(12000);
    private readonly int[] cornerIndex = new int[8];
    private readonly float[] cornerValue = new float[8];
    private readonly Vector3[] edgeVertex = new Vector3[12];
    private readonly bool[] edgeValid = new bool[12];

    private Material wireMaterial;
    private Material surfaceMaterial;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private float BoundMin => worldMin + 0.25f;
    private float BoundMax => worldMin + (gridSize - 1) * spacing - 0.25f;

    private void Awake()
    {
        BuildGrid();
        BuildResources();
        ResetBalls();
    }

    private void OnDestroy()
    {
        if (surfaceMesh != null) Destroy(surfaceMesh);
        if (wireMaterial != null) Destroy(wireMaterial);
        if (surfaceMaterial != null) Destroy(surfaceMaterial);
    }

    private void BuildGrid()
    {
        int count = gridSize * gridSize * gridSize;
        field = new float[count];
        gridPoints = new Vector3[count];

        for (int i = 0; i < gridSize; i++)
        {
            for (int j = 0; j < gridSize; j++)
            {
                for (int k = 0; k < gridSize; k++)
                {
                    gridPoints[Flat(i, j, k)] = new Vector3(
                        worldMin + i * spacing,
                        worldMin + j * spacing,
                        worldMin + k * spacing);
                }
            }
        }
    }

    private void BuildResources()
    {
        surfaceMesh = new Mesh { name = "MetaballIsosurface" };
        surfaceMesh.MarkDynamic();

        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = surfaceMesh;
        meshRenderer = gameObject.AddComponent<MeshRenderer>();

        Shader shader = Shader.Find("Standard");
        surfaceMaterial = shader != null ? new Material(shader) : new Material(Shader.Find("Diffuse"));
        surfaceMaterial.color = new Color(0.15f, 0.55f, 1f, 0.82f);
        surfaceMaterial.SetFloat("_Mode", 3); // transparent
        surfaceMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        surfaceMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        surfaceMaterial.SetInt("_ZWrite", 0);
        surfaceMaterial.EnableKeyword("_ALPHABLEND_ON");
        surfaceMaterial.renderQueue = 3000;
        meshRenderer.sharedMaterial = surfaceMaterial;

        Shader lineShader = Shader.Find("Sprites/Default");
        wireMaterial = lineShader != null ? new Material(lineShader) : new Material(Shader.Find("Diffuse"));
    }

    public void ResetBalls()
    {
        balls.Clear();
        AddBall();
        AddBall();
        Rebuild();
    }

    public Metaball AddBall()
    {
        if (balls.Count >= maxBalls) return null;

        float min = BoundMin, max = BoundMax;
        var ball = new Metaball
        {
            center = new Vector3(
                UnityEngine.Random.Range(min, max),
                UnityEngine.Random.Range(min, max),
                UnityEngine.Random.Range(min, max)),
            radius = UnityEngine.Random.Range(0.04f, 0.07f),
            direction = UnityEngine.Random.onUnitSphere
        };
        balls.Add(ball);
        return ball;
    }

    public bool RemoveLastBall()
    {
        if (balls.Count == 0) return false;
        balls.RemoveAt(balls.Count - 1);
        return true;
    }

    public void SetPotential(PotentialFunction value)
    {
        potential = value;
        isoLevel = value == PotentialFunction.InverseDistance ? 0.3f :
                   value == PotentialFunction.InverseSquare ? 0.35f : 0.45f;
    }

    private void Update()
    {
        Step(Time.deltaTime);
        Rebuild();
    }

    private void Step(float dt)
    {
        float min = BoundMin, max = BoundMax;
        float move = speed * Mathf.Min(dt, 0.05f);

        foreach (Metaball ball in balls)
        {
            Vector3 c = ball.center + ball.direction * move;
            Vector3 d = ball.direction;

            if (c.x < min) { c.x = min + (min - c.x); d.x = Mathf.Abs(d.x); }
            if (c.x > max) { c.x = max - (c.x - max); d.x = -Mathf.Abs(d.x); }
            if (c.y < min) { c.y = min + (min - c.y); d.y = Mathf.Abs(d.y); }
            if (c.y > max) { c.y = max - (c.y - max); d.y = -Mathf.Abs(d.y); }
            if (c.z < min) { c.z = min + (min - c.z); d.z = Mathf.Abs(d.z); }
            if (c.z > max) { c.z = max - (c.z - max); d.z = -Mathf.Abs(d.z); }

            ball.center = c;
            ball.direction = d.normalized;
        }
    }

    private float Evaluate(float radius, float distance)
    {
        switch (potential)
        {
            case PotentialFunction.InverseSquare:
                return radius * radius / Mathf.Max(distance * distance, 1e-5f);
            case PotentialFunction.Gaussian:
                return Mathf.Exp(-distance * distance / (2f * radius * radius));
            default:
                return radius / Mathf.Max(distance, 1e-5f);
        }
    }

    private void ComputeField()
    {
        Array.Clear(field, 0, field.Length);

        foreach (Metaball ball in balls)
        {
            Vector3 c = ball.center;
            float r = ball.radius;

            for (int i = 0; i < gridSize; i++)
            {
                for (int j = 0; j < gridSize; j++)
                {
                    for (int k = 0; k < gridSize; k++)
                    {
                        int idx = Flat(i, j, k);
                        Vector3 p = gridPoints[idx];
                        float dx = p.x - c.x, dy = p.y - c.y, dz = p.z - c.z;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                        field[idx] += Evaluate(r, dist);
                    }
                }
            }
        }
    }

    private void Rebuild()
    {
        ComputeField();
        verts.Clear();
        tris.Clear();

        for (int i = 0; i < gridSize - 1; i++)
        {
            for (int j = 0; j < gridSize - 1; j++)
            {
                for (int k = 0; k < gridSize - 1; k++)
                {
                    PolygoniseCell(i, j, k);
                }
            }
        }

        surfaceMesh.Clear();
        if (verts.Count > 0)
        {
            surfaceMesh.SetVertices(verts);
            surfaceMesh.SetTriangles(tris, 0);
            surfaceMesh.RecalculateNormals();
            surfaceMesh.RecalculateBounds();
        }
    }

    private void PolygoniseCell(int i, int j, int k)
    {
        // Corner order matches the original Grid::initializeGridCell.
        cornerIndex[0] = Flat(i,     j,     k);
        cornerIndex[1] = Flat(i + 1, j,     k);
        cornerIndex[2] = Flat(i + 1, j,     k + 1);
        cornerIndex[3] = Flat(i,     j,     k + 1);
        cornerIndex[4] = Flat(i,     j + 1, k);
        cornerIndex[5] = Flat(i + 1, j + 1, k);
        cornerIndex[6] = Flat(i + 1, j + 1, k + 1);
        cornerIndex[7] = Flat(i,     j + 1, k + 1);

        int cubeIndex = 0;
        for (int c = 0; c < 8; c++)
        {
            cornerValue[c] = field[cornerIndex[c]];
            if (cornerValue[c] < isoLevel) cubeIndex |= 1 << c;
        }

        int edges = MarchingCubesTables.EdgeTable[cubeIndex];
        if (edges == 0) return;

        for (int e = 0; e < 12; e++) edgeValid[e] = false;

        if ((edges & 1) != 0)     SetEdge(0, 0, 1);
        if ((edges & 2) != 0)     SetEdge(1, 1, 2);
        if ((edges & 4) != 0)     SetEdge(2, 2, 3);
        if ((edges & 8) != 0)     SetEdge(3, 3, 0);
        if ((edges & 16) != 0)    SetEdge(4, 4, 5);
        if ((edges & 32) != 0)    SetEdge(5, 5, 6);
        if ((edges & 64) != 0)    SetEdge(6, 6, 7);
        if ((edges & 128) != 0)   SetEdge(7, 7, 4);
        if ((edges & 256) != 0)   SetEdge(8, 0, 4);
        if ((edges & 512) != 0)   SetEdge(9, 1, 5);
        if ((edges & 1024) != 0)  SetEdge(10, 2, 6);
        if ((edges & 2048) != 0)  SetEdge(11, 3, 7);

        for (int t = 0; MarchingCubesTables.TriTable[cubeIndex, t] != -1; t += 3)
        {
            int e0 = MarchingCubesTables.TriTable[cubeIndex, t];
            int e1 = MarchingCubesTables.TriTable[cubeIndex, t + 1];
            int e2 = MarchingCubesTables.TriTable[cubeIndex, t + 2];
            if (!edgeValid[e0] || !edgeValid[e1] || !edgeValid[e2]) continue;

            int first = verts.Count;
            verts.Add(edgeVertex[e0]);
            verts.Add(edgeVertex[e1]);
            verts.Add(edgeVertex[e2]);
            tris.Add(first);
            tris.Add(first + 1);
            tris.Add(first + 2);
        }
    }

    private void SetEdge(int edge, int a, int b)
    {
        float va = cornerValue[a], vb = cornerValue[b];
        float denom = vb - va;
        float t = Mathf.Abs(denom) < 1e-7f ? 0.5f : (isoLevel - va) / denom;
        t = Mathf.Clamp01(t);
        edgeVertex[edge] = Vector3.Lerp(gridPoints[cornerIndex[a]], gridPoints[cornerIndex[b]], t);
        edgeValid[edge] = true;
    }

    private int Flat(int i, int j, int k)
    {
        return (i * gridSize + j) * gridSize + k;
    }

    /// <summary>Draw blue wireframe and the coloured bounding box, like the original OpenGL view.</summary>
    private void OnRenderObject()
    {
        if (wireMaterial == null) return;

        GL.PushMatrix();
        wireMaterial.SetPass(0);

        if (verts.Count > 0)
        {
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.05f, 0.35f, 1f, 1f));
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 a = verts[tris[t]];
                Vector3 b = verts[tris[t + 1]];
                Vector3 c = verts[tris[t + 2]];
                GL.Vertex(a); GL.Vertex(b);
                GL.Vertex(b); GL.Vertex(c);
                GL.Vertex(c); GL.Vertex(a);
            }
            GL.End();
        }

        // bounding cage of the sampling volume
        float lo = worldMin, hi = worldMin + (gridSize - 1) * spacing;
        Vector3[] v =
        {
            new Vector3(lo,lo,lo), new Vector3(hi,lo,lo), new Vector3(hi,hi,lo), new Vector3(lo,hi,lo),
            new Vector3(lo,lo,hi), new Vector3(hi,lo,hi), new Vector3(hi,hi,hi), new Vector3(lo,hi,hi)
        };
        int[,] edges = { {0,1},{1,2},{2,3},{3,0}, {4,5},{5,6},{6,7},{7,4}, {0,4},{1,5},{2,6},{3,7} };
        Color[] colors =
        {
            new Color(1,0.2f,0.2f,1), new Color(1,0.9f,0.1f,1),
            new Color(0.1f,1,0.2f,1), new Color(0.1f,0.9f,1,1)
        };
        for (int face = 0; face < 4; face++)
        {
            GL.Begin(GL.LINES);
            GL.Color(colors[face]);
            for (int e = face * 3; e < face * 3 + 3; e++)
            {
                GL.Vertex(v[edges[e, 0]]);
                GL.Vertex(v[edges[e, 1]]);
            }
            GL.End();
        }

        GL.PopMatrix();
    }
}
