using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bootstrap
{
    static bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (built) return;
        built = true;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        GameInput.TouchMode = Application.isMobilePlatform;
        Physics.IgnoreLayerCollision(Layers.Debris, Layers.Player);
        new GameObject("TouchControls").AddComponent<TouchControls>();
        Updater.Run(StartGame);
    }

    static void StartGame()
    {
        SetupLighting();
        BuildWorld();

        var pGo = new GameObject("Player");
        pGo.transform.position = new Vector3(0f, 0.05f, 0f);
        var cc = pGo.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.4f;
        cc.skinWidth = 0.05f;

        var camRoot = new GameObject("CameraRoot").transform;
        camRoot.SetParent(pGo.transform, false);
        camRoot.localPosition = new Vector3(0f, 1.62f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(camRoot, false);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();
        if (camGo.GetComponent<UniversalAdditionalCameraData>() == null) camGo.AddComponent<UniversalAdditionalCameraData>();

        var player = pGo.AddComponent<PlayerController>();
        player.Init(cc, camRoot);

        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(pGo.transform, false);
        var body = bodyGo.AddComponent<CharacterBody>();
        body.Init();
        player.Body = body;

        var hands = new GameObject("Hands").AddComponent<FirstPersonHands>();
        hands.Init(player, cam);
        hands.Tools.Equip(1);

        new GameObject("Hud").AddComponent<Hud>().Init(hands.Tools, hands);

        SetLayer(pGo, Layers.Player);
    }

    static void SetLayer(GameObject go, int layer)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static void SetupLighting()
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.96f, 0.88f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        RenderSettings.sun = sun;

        var sky = Resources.Load<Material>("Sky");
        if (sky != null) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.004f;
        RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.9f);
        DynamicGI.UpdateEnvironment();
    }

    static void BuildWorld()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(120f, 1f, 120f);
        var mat = AssetSwap.NewMaterial(Color.white);
        mat.SetFloat("_Smoothness", 0f);
        mat.SetTexture("_BaseMap", Placeholders.GrassTexture());
        mat.SetTextureScale("_BaseMap", new Vector2(40f, 40f));
        ground.GetComponent<Renderer>().sharedMaterial = mat;

        var walls = new GameObject("Bounds");
        AddWall(walls, new Vector3(60.5f, 4f, 0f), new Vector3(1f, 10f, 122f));
        AddWall(walls, new Vector3(-60.5f, 4f, 0f), new Vector3(1f, 10f, 122f));
        AddWall(walls, new Vector3(0f, 4f, 60.5f), new Vector3(122f, 10f, 1f));
        AddWall(walls, new Vector3(0f, 4f, -60.5f), new Vector3(122f, 10f, 1f));

        var rng = new System.Random(7);
        var placed = new System.Collections.Generic.List<Vector3>();
        int guard = 0;
        while (placed.Count < 30 && guard++ < 500)
        {
            var p = new Vector3((float)(rng.NextDouble() * 100 - 50), 0f, (float)(rng.NextDouble() * 100 - 50));
            if (p.magnitude < 7f) continue;
            bool near = false;
            foreach (var q in placed)
                if ((q - p).sqrMagnitude < 36f) { near = true; break; }
            if (near) continue;
            placed.Add(p);
            TreeFactory.Create(p, (float)(rng.NextDouble() * 360), 0.85f + (float)rng.NextDouble() * 0.4f);
        }
    }

    static void AddWall(GameObject parent, Vector3 pos, Vector3 size)
    {
        var c = parent.AddComponent<BoxCollider>();
        c.center = pos;
        c.size = size;
    }
}
