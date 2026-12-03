using UnityEngine;

public static class AssetSwap
{
    public static bool TryLoad(string folder, out GameObject instance)
    {
        instance = null;
        var model = Resources.Load<GameObject>(folder + "/model");
        if (model == null) return false;
        instance = Object.Instantiate(model);
        var tex = Resources.Load<Texture2D>(folder + "/texture");
        if (tex != null) ApplyTexture(instance, tex);
        else FixMaterials(instance);
        foreach (var c in instance.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        return true;
    }

    public static Material NewMaterial(Color color)
    {
        var src = Resources.Load<Material>("BaseLit");
        var m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.15f);
        return m;
    }

    public static void ApplyTexture(GameObject go, Texture2D tex)
    {
        var mat = NewMaterial(Color.white);
        mat.SetTexture("_BaseMap", tex);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    static void FixMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var src = r.sharedMaterials;
            var mats = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var m = src[i];
                bool bad = m == null || m.shader == null || m.shader.name.StartsWith("Standard") || m.shader.name.StartsWith("Hidden/");
                if (!bad) { mats[i] = m; continue; }
                var fixedMat = NewMaterial(m != null && m.HasProperty("_Color") ? m.color : Color.white);
                if (m != null && m.HasProperty("_MainTex") && m.mainTexture != null) fixedMat.SetTexture("_BaseMap", m.mainTexture);
                mats[i] = fixedMat;
            }
            r.sharedMaterials = mats;
        }
    }

    public static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position + Vector3.up, Vector3.one);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    public static T LoadJson<T>(string path) where T : class
    {
        var ta = Resources.Load<TextAsset>(path);
        if (ta == null) return null;
        try { return JsonUtility.FromJson<T>(ta.text); }
        catch { return null; }
    }
}
