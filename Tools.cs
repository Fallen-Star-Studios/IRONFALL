using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ToolGrip
{
    public float[] pos;
    public float[] rot;
    public float scale;
}

public class ToolDef
{
    public readonly string Name;
    public readonly string Folder;
    public readonly Func<GameObject> Procedural;
    public Vector3 GripPos;
    public Vector3 GripRot;
    public float GripScale = 1f;
    public float Damage = 1f;
    public float Reach = 2.8f;
    public float SwingTime = 0.6f;
    public float HitAt = 0.55f;

    public ToolDef(string name, Func<GameObject> procedural)
    {
        Name = name;
        Folder = "Tools/" + name;
        Procedural = procedural;
    }

    public GameObject Create()
    {
        GameObject model;
        bool custom = AssetSwap.TryLoad(Folder, out model);
        Vector3 p = Vector3.zero;
        Vector3 r = Vector3.zero;
        float s = 1f;
        if (!custom)
        {
            model = Procedural();
            p = GripPos;
            r = GripRot;
            s = GripScale;
        }
        var grip = AssetSwap.LoadJson<ToolGrip>(Folder + "/tool");
        if (grip != null)
        {
            if (grip.pos != null && grip.pos.Length == 3) p = new Vector3(grip.pos[0], grip.pos[1], grip.pos[2]);
            if (grip.rot != null && grip.rot.Length == 3) r = new Vector3(grip.rot[0], grip.rot[1], grip.rot[2]);
            if (grip.scale > 0f) s = grip.scale;
        }

        var holder = new GameObject(Name + "Grip");
        model.transform.SetParent(holder.transform, false);
        model.transform.localPosition = p;
        model.transform.localEulerAngles = r;
        model.transform.localScale = Vector3.one * s;
        foreach (var rend in holder.GetComponentsInChildren<Renderer>(true))
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return holder;
    }
}

public static class ToolRegistry
{
    public static readonly List<ToolDef> All = new List<ToolDef>
    {
        new ToolDef("Axe", Placeholders.Axe) { GripPos = new Vector3(0f, -0.08f, -0.06f), GripRot = new Vector3(35f, 0f, 0f) }
    };
}

public class ToolHolder : MonoBehaviour
{
    public Transform Socket;
    public Camera Cam;
    public int Slot { get; private set; }
    public event Action Changed;

    GameObject held;
    float swingT = -1f;
    bool hitDone;

    public ToolDef Current
    {
        get { return Slot > 0 && Slot <= ToolRegistry.All.Count ? ToolRegistry.All[Slot - 1] : null; }
    }

    public float SwingProgress
    {
        get { return swingT < 0f || Current == null ? -1f : swingT / Current.SwingTime; }
    }

    public void Equip(int slot)
    {
        slot = Mathf.Clamp(slot, 0, ToolRegistry.All.Count);
        Slot = slot;
        swingT = -1f;
        if (held != null) Destroy(held);
        held = null;
        if (Current != null)
        {
            held = Current.Create();
            held.transform.SetParent(Socket, false);
            held.transform.localPosition = Vector3.zero;
            held.transform.localRotation = Quaternion.identity;
        }
        if (Changed != null) Changed();
    }

    void Update()
    {
        if (GameInput.NextTool) Equip((Slot + 1) % (ToolRegistry.All.Count + 1));
        int key = GameInput.SlotKey();
        if (key >= 0 && key <= ToolRegistry.All.Count && key != Slot) Equip(key);

        var tool = Current;
        if (tool == null) return;

        if (swingT < 0f)
        {
            if (GameInput.UseHeld)
            {
                swingT = 0f;
                hitDone = false;
            }
            return;
        }

        swingT += Time.deltaTime;
        if (!hitDone && swingT >= tool.HitAt * tool.SwingTime)
        {
            hitDone = true;
            Strike(tool);
        }
        if (swingT >= tool.SwingTime) swingT = -1f;
    }

    void Strike(ToolDef tool)
    {
        var ray = new Ray(Cam.transform.position, Cam.transform.forward);
        RaycastHit hit;
        if (!Physics.SphereCast(ray, 0.2f, out hit, tool.Reach, Layers.HitMask, QueryTriggerInteraction.Ignore)) return;
        var c = hit.collider.GetComponentInParent<Choppable>();
        if (c != null) c.Hit(tool.Damage, Cam.transform.position, hit.point);
    }
}
