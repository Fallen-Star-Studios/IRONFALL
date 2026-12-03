using UnityEngine;

public static class Layers
{
    public const int Player = 2;
    public const int Debris = 8;
    public const int HitMask = ~((1 << Player) | (1 << Debris));
}

public static class Placeholders
{
    static readonly Color Wood = new Color(0.42f, 0.28f, 0.14f);
    static readonly Color Metal = new Color(0.62f, 0.65f, 0.7f);

    static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Color color, bool collider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = AssetSwap.NewMaterial(color);
        return go;
    }

    public static GameObject Axe()
    {
        var root = new GameObject("ProcAxe");
        Part(PrimitiveType.Cylinder, root.transform, "Handle", new Vector3(0f, 0.25f, 0f), new Vector3(0.04f, 0.35f, 0.04f), Wood, false);
        Part(PrimitiveType.Cube, root.transform, "Blade", new Vector3(0f, 0.5f, 0.07f), new Vector3(0.03f, 0.15f, 0.14f), Metal, false);
        Part(PrimitiveType.Cube, root.transform, "Poll", new Vector3(0f, 0.5f, -0.035f), new Vector3(0.05f, 0.08f, 0.06f), Metal, false);
        return root;
    }

    public static GameObject Tree()
    {
        var root = new GameObject("ProcTree");
        Part(PrimitiveType.Cylinder, root.transform, "Trunk", new Vector3(0f, 2.2f, 0f), new Vector3(0.5f, 2.2f, 0.5f), Wood, false);
        Part(PrimitiveType.Sphere, root.transform, "LeavesLow", new Vector3(0f, 4.6f, 0f), Vector3.one * 3.4f, new Color(0.16f, 0.42f, 0.14f), false);
        Part(PrimitiveType.Sphere, root.transform, "LeavesMid", new Vector3(0.3f, 5.8f, 0.1f), Vector3.one * 2.6f, new Color(0.2f, 0.5f, 0.16f), false);
        Part(PrimitiveType.Sphere, root.transform, "LeavesTop", new Vector3(0f, 6.8f, 0f), Vector3.one * 1.6f, new Color(0.26f, 0.56f, 0.2f), false);
        return root;
    }

    public static GameObject Hand()
    {
        var root = new GameObject("ProcHand");
        var skin = new Color(0.87f, 0.68f, 0.55f);
        Part(PrimitiveType.Cube, root.transform, "Palm", new Vector3(0f, 0.025f, 0.05f), new Vector3(0.09f, 0.03f, 0.1f), skin, false);
        Part(PrimitiveType.Cube, root.transform, "Fingers", new Vector3(0f, 0.025f, 0.14f), new Vector3(0.08f, 0.02f, 0.08f), skin, false);
        return root;
    }

    public static GameObject Stump()
    {
        var root = new GameObject("ProcStump");
        Part(PrimitiveType.Cylinder, root.transform, "Stump", new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.35f, 0.55f), Wood, false);
        return root;
    }

    public static void Chips(Vector3 point)
    {
        for (int i = 0; i < 6; i++)
        {
            var c = Part(PrimitiveType.Cube, null, "Chip", point, Vector3.one * 0.07f, Wood, true);
            c.layer = Layers.Debris;
            c.transform.rotation = Random.rotation;
            var rb = c.AddComponent<Rigidbody>();
            rb.mass = 0.1f;
            rb.AddForce(new Vector3(Random.Range(-2f, 2f), Random.Range(1.5f, 3.5f), Random.Range(-2f, 2f)), ForceMode.Impulse);
            Object.Destroy(c, 1.4f);
        }
    }

    public static Texture2D GrassTexture()
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var px = new Color[n * n];
        var dark = new Color(0.17f, 0.36f, 0.11f);
        var light = new Color(0.34f, 0.55f, 0.2f);
        var rng = new System.Random(12);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / n;
                float v = (float)y / n;
                float s = 0.5f
                    + 0.22f * Mathf.Sin(6.2832f * 3f * u) * Mathf.Sin(6.2832f * 2f * v)
                    + 0.16f * Mathf.Sin(6.2832f * (7f * u + 5f * v))
                    + 0.1f * Mathf.Sin(6.2832f * (11f * u - 13f * v));
                s += ((float)rng.NextDouble() - 0.5f) * 0.28f;
                px[y * n + x] = Color.Lerp(dark, light, Mathf.Clamp01(s));
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }
}
