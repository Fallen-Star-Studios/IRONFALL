using System.Collections;
using UnityEngine;

public class Choppable : MonoBehaviour
{
    public float MaxHealth = 5f;

    float health;
    float shake;
    bool dead;
    Transform visual;
    CapsuleCollider col;
    Vector3 startPos;
    Quaternion startRot;

    public void Init(Transform visualRoot, CapsuleCollider capsule)
    {
        visual = visualRoot;
        col = capsule;
        health = MaxHealth;
        startPos = transform.position;
        startRot = transform.rotation;
    }

    public void Hit(float damage, Vector3 from, Vector3 point)
    {
        if (dead) return;
        health -= damage;
        shake = 1f;
        Placeholders.Chips(point);
        if (health <= 0f) StartCoroutine(Fell(from));
    }

    void Update()
    {
        if (shake <= 0f || dead) return;
        shake = Mathf.Max(0f, shake - Time.deltaTime * 3f);
        float t = Time.time * 60f;
        visual.localRotation = Quaternion.Euler(Mathf.Sin(t) * shake * 2.5f, 0f, Mathf.Cos(t * 0.9f) * shake * 2.5f);
        if (shake <= 0f) visual.localRotation = Quaternion.identity;
    }

    IEnumerator Fell(Vector3 from)
    {
        dead = true;
        col.enabled = false;
        visual.localRotation = Quaternion.identity;

        GameObject stump;
        if (!AssetSwap.TryLoad("Props/Stump", out stump)) stump = Placeholders.Stump();
        stump.name = "Stump";
        stump.transform.SetPositionAndRotation(startPos, startRot);
        var sc = stump.AddComponent<CapsuleCollider>();
        sc.radius = 0.32f;
        sc.height = 0.7f;
        sc.center = new Vector3(0f, 0.35f, 0f);

        Vector3 away = transform.position - from;
        away.y = 0f;
        if (away.sqrMagnitude < 0.001f) away = transform.forward;
        away.Normalize();
        Vector3 axis = Vector3.Cross(Vector3.up, away);

        float t = 0f;
        const float dur = 1.5f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            transform.rotation = Quaternion.AngleAxis(88f * k * k * k, axis) * startRot;
            yield return null;
        }

        t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float bounce = Mathf.Sin(t / 0.35f * Mathf.PI) * 3f;
            transform.rotation = Quaternion.AngleAxis(88f - bounce, axis) * startRot;
            yield return null;
        }

        yield return new WaitForSeconds(5f);
        visual.gameObject.SetActive(false);
        yield return new WaitForSeconds(30f);

        Destroy(stump);
        transform.SetPositionAndRotation(startPos, startRot);
        visual.gameObject.SetActive(true);
        health = MaxHealth;
        col.enabled = true;
        dead = false;
    }
}

public static class TreeFactory
{
    public static GameObject Create(Vector3 pos, float yaw, float scale)
    {
        var root = new GameObject("Tree");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        root.transform.localScale = Vector3.one * scale;

        GameObject visual;
        if (!AssetSwap.TryLoad("Props/Tree", out visual)) visual = Placeholders.Tree();
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);

        Bounds b = AssetSwap.WorldBounds(visual);
        var cap = root.AddComponent<CapsuleCollider>();
        float height = b.size.y / scale;
        cap.height = height;
        cap.radius = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) / scale * 0.12f, 0.2f, 0.6f);
        cap.center = new Vector3(0f, height * 0.5f, 0f);

        root.AddComponent<Choppable>().Init(visual.transform, cap);
        return root;
    }
}
