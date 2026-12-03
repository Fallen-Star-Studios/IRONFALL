using UnityEngine;
using UnityEngine.Rendering;

public class FirstPersonHands : MonoBehaviour
{
    public ToolHolder Tools { get; private set; }

    PlayerController player;
    Camera viewCam;
    Renderer[] leftRs = new Renderer[0];
    Renderer[] rightRs = new Renderer[0];
    bool leftLoaded;
    bool rightLoaded;
    string leftShader = "none";
    string rightShader = "none";
    Transform viewRoot;
    Transform leftPivot;
    Transform rightPivot;
    float bobT;
    float bobAmp;
    float dip;
    float dipVel;
    float swap;
    float sprintBlend;

    public void Init(PlayerController p, Camera cam)
    {
        player = p;
        viewCam = cam;
        viewRoot = new GameObject("Viewmodel").transform;
        viewRoot.SetParent(cam.transform, false);

        leftPivot = MakePivot("LeftPivot", new Vector3(-0.2f, -0.2f, 0.05f));
        rightPivot = MakePivot("RightPivot", new Vector3(0.2f, -0.2f, 0.05f));
        MakeHand(leftPivot, false);
        Transform rightHolder = MakeHand(rightPivot, true);

        var socket = new GameObject("ToolSocket").transform;
        socket.SetParent(rightHolder, false);
        socket.localPosition = new Vector3(0f, 0.04f, -0.04f);

        Tools = gameObject.AddComponent<ToolHolder>();
        Tools.Socket = socket;
        Tools.Cam = cam;
        Tools.Changed += () => swap = 1f;

        player.Landed += impact => dipVel -= Mathf.Clamp(impact * 0.03f, 0.1f, 0.6f);
    }

    Transform MakePivot(string name, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(viewRoot, false);
        t.localPosition = pos;
        return t;
    }

    Transform MakeHand(Transform pivot, bool right)
    {
        var holder = new GameObject(right ? "RightHand" : "LeftHand").transform;
        holder.SetParent(pivot, false);
        holder.localPosition = new Vector3(0f, 0f, 0.36f);
        holder.localRotation = Quaternion.Euler(8f, right ? -8f : 8f, 0f);

        var prefab = Resources.Load<GameObject>("Character/hand");
        GameObject model;
        if (prefab != null)
        {
            model = Instantiate(prefab, holder, false);
        }
        else
        {
            Debug.LogWarning("Character/hand model not found, using placeholder hands.");
            model = Placeholders.Hand();
            model.transform.SetParent(holder, false);
        }
        model.name = "HandModel";
        model.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        model.transform.localScale = new Vector3(right ? -1f : 1f, 1f, 1f);

        string shaderName = "none";
        var first = model.GetComponentInChildren<Renderer>(true);
        if (first != null && first.sharedMaterial != null && first.sharedMaterial.shader != null) shaderName = first.sharedMaterial.shader.name;

        var skin = AssetSwap.NewMaterial(new Color(0.87f, 0.68f, 0.55f));
        skin.SetFloat("_Cull", 0f);
        var rs = model.GetComponentsInChildren<Renderer>(true);
        foreach (var r in rs)
        {
            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = skin;
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) smr.updateWhenOffscreen = true;
        }
        if (right) { rightRs = rs; rightLoaded = prefab != null; rightShader = shaderName; }
        else { leftRs = rs; leftLoaded = prefab != null; leftShader = shaderName; }
        return holder;
    }

    public string DebugInfo()
    {
        return Describe("L", leftLoaded, leftShader, leftRs) + "\n" + Describe("R", rightLoaded, rightShader, rightRs);
    }

    string Describe(string tag, bool loaded, string shader, Renderer[] rs)
    {
        int vis = 0;
        foreach (var r in rs)
            if (r != null && r.isVisible) vis++;
        Vector3 sp = Vector3.zero;
        Vector3 size = Vector3.zero;
        if (rs.Length > 0 && rs[0] != null)
        {
            sp = viewCam.WorldToScreenPoint(rs[0].bounds.center);
            size = rs[0].bounds.size;
        }
        return tag + " loaded=" + loaded + " renderers=" + rs.Length + " visible=" + vis + " origShader=" + shader + " size=" + size.ToString("F2") + " screen=" + sp.ToString("F0");
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float speed = player.HorizontalSpeed;
        bool moving = player.Grounded && speed > 0.2f;

        float targetAmp = !moving ? 0f : (player.Running ? 1f : 0.55f);
        bobAmp = Mathf.MoveTowards(bobAmp, targetAmp, dt * 5f);
        if (moving) bobT += dt * (player.Running ? 12f : 8.5f);
        float breathe = Mathf.Sin(Time.time * 1.6f) * 0.003f;

        float air = player.Grounded ? 0f : Mathf.Clamp(-player.VerticalSpeed * 0.006f, -0.06f, 0.06f);
        dipVel += (-120f * dip - 14f * dipVel) * dt;
        dip += dipVel * dt;

        viewRoot.localPosition = new Vector3(
            Mathf.Sin(bobT) * 0.012f * bobAmp,
            -Mathf.Abs(Mathf.Cos(bobT)) * 0.018f * bobAmp + breathe + air + dip,
            0f);

        sprintBlend = Mathf.MoveTowards(sprintBlend, player.Running && player.Grounded ? 1f : 0f, dt * 4f);
        viewRoot.localRotation = Quaternion.Euler(sprintBlend * 6f, 0f, Mathf.Sin(bobT * 0.5f) * 0.8f * bobAmp);

        swap = Mathf.MoveTowards(swap, 0f, dt * 4f);
        float rightAngle = Tools.Current != null ? -8f : 0f;
        float p = Tools.SwingProgress;
        if (p >= 0f) rightAngle = SwingAngle(p);
        rightAngle += swap * 60f;

        rightPivot.localRotation = Quaternion.Euler(rightAngle, 0f, 0f);
        leftPivot.localRotation = Quaternion.Euler(swap * 30f, 0f, 0f);
    }

    static float SwingAngle(float p)
    {
        if (p < 0.3f) return Mathf.Lerp(-8f, -55f, Mathf.SmoothStep(0f, 1f, p / 0.3f));
        if (p < 0.6f)
        {
            float k = (p - 0.3f) / 0.3f;
            return Mathf.Lerp(-55f, 40f, k * k);
        }
        return Mathf.Lerp(40f, -8f, Mathf.SmoothStep(0f, 1f, (p - 0.6f) / 0.4f));
    }
}
