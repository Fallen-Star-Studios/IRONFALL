using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class CharacterBody : MonoBehaviour
{
    Animation anim;
    readonly Dictionary<string, string> clips = new Dictionary<string, string>();
    string current;

    public void Init()
    {
        var prefab = Resources.Load<GameObject>("Character/character");
        GameObject body;
        if (prefab != null)
        {
            body = Instantiate(prefab);
        }
        else
        {
            Debug.LogWarning("Character/character model not found, using a capsule.");
            body = new GameObject("FallbackBody");
            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.SetParent(body.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            cap.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
        }

        body.name = "CharacterModel";
        body.transform.SetParent(transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;

        foreach (var r in body.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            r.receiveShadows = false;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) smr.updateWhenOffscreen = true;
        }

        anim = body.GetComponentInChildren<Animation>();
        if (anim == null)
        {
            if (prefab != null) Debug.LogWarning("No legacy Animation on the character. Set the glb importer Animation Method to Legacy.");
            return;
        }

        anim.playAutomatically = false;
        anim.Stop();
        foreach (AnimationState s in anim)
        {
            string n = s.name.ToLowerInvariant();
            s.wrapMode = WrapMode.Loop;
            if (n.Contains("idle")) clips["idle"] = s.name;
            else if (n.Contains("walk")) clips["walk"] = s.name;
            else if (n.Contains("run")) clips["run"] = s.name;
            else if (n.Contains("jump"))
            {
                clips["jump"] = s.name;
                s.wrapMode = WrapMode.ClampForever;
            }
        }
        Play("idle", 1f);
    }

    public void Tick(float speed, bool grounded, bool running)
    {
        if (anim == null) return;
        string key;
        float rate = 1f;
        if (!grounded)
        {
            if (clips.ContainsKey("jump")) key = "jump";
            else { key = "run"; rate = 0.35f; }
        }
        else if (speed < 0.2f)
        {
            key = "idle";
        }
        else if (running)
        {
            key = "run";
            rate = Mathf.Clamp(speed / PlayerController.RunSpeed, 0.6f, 1.3f);
        }
        else
        {
            key = "walk";
            rate = Mathf.Clamp(speed / PlayerController.WalkSpeed, 0.6f, 1.3f);
        }
        Play(key, rate);
    }

    void Play(string key, float rate)
    {
        string clip;
        if (!clips.TryGetValue(key, out clip)) return;
        if (current != clip)
        {
            anim[clip].time = 0f;
            anim.CrossFade(clip, 0.2f);
            current = clip;
        }
        anim[clip].speed = rate;
    }
}
