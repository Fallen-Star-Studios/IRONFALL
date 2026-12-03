using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class TouchControls : MonoBehaviour
{
    Canvas canvas;
    RectTransform joyBase;
    RectTransform joyKnob;
    RectTransform jumpBtn;
    RectTransform useBtn;
    RectTransform toolBtn;
    RectTransform sprintBtn;
    Image sprintImg;
    Vector2 joyHome;
    Vector2 joyOrigin;
    Vector2 lastLook;
    int joyId = -1;
    int lookId = -1;
    int useId = -1;
    float joyRadius;
    bool sprintLatched;
    float scale;

    static readonly Color Idle = new Color(1f, 1f, 1f, 0.28f);
    static readonly Color On = new Color(1f, 0.8f, 0.3f, 0.6f);

    void Start()
    {
        GameInput.TouchMode = Application.isMobilePlatform;
        scale = Ui.Scale;
        joyRadius = 110f * scale;
        joyHome = new Vector2(190f * scale, 190f * scale);

        canvas = Ui.CreateCanvas("TouchUi", 50);
        canvas.transform.SetParent(transform, false);
        var bl = new Vector2(0f, 0f);
        var br = new Vector2(1f, 0f);
        var tr = new Vector2(1f, 1f);

        joyBase = Ui.MakeImage(canvas.transform, "JoyBase", bl, joyHome, Vector2.one * 230f * scale, new Color(1f, 1f, 1f, 0.16f), Ui.Circle).rectTransform;
        joyKnob = Ui.MakeImage(canvas.transform, "JoyKnob", bl, joyHome, Vector2.one * 100f * scale, new Color(1f, 1f, 1f, 0.4f), Ui.Circle).rectTransform;
        useBtn = MakeButton("USE", br, new Vector2(-160f, 170f), 160f, out _);
        jumpBtn = MakeButton("JUMP", br, new Vector2(-140f, 360f), 120f, out _);
        sprintBtn = MakeButton("RUN", br, new Vector2(-350f, 120f), 100f, out sprintImg);
        toolBtn = MakeButton("TOOL", tr, new Vector2(-110f, -110f), 110f, out _);
    }

    RectTransform MakeButton(string label, Vector2 anchor, Vector2 pos, float size, out Image img)
    {
        img = Ui.MakeImage(canvas.transform, label, anchor, pos * scale, Vector2.one * size * scale, Idle, Ui.Circle);
        Ui.MakeLabel(img.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * scale, label, Mathf.RoundToInt(22f * scale), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f));
        return img.rectTransform;
    }

    static bool Hit(RectTransform rt, Vector2 p)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rt, p, null);
    }

    void Update()
    {
        if (Application.isEditor && Input.GetKeyDown(KeyCode.F1)) GameInput.TouchMode = !GameInput.TouchMode;
        canvas.enabled = GameInput.TouchMode;
        GameInput.TouchLook = Vector2.zero;
        if (!GameInput.TouchMode)
        {
            GameInput.TouchMove = Vector2.zero;
            return;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            switch (t.phase)
            {
                case TouchPhase.Began: Begin(t); break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary: Hold(t); break;
                default: End(t); break;
            }
        }

        GameInput.TouchSprint = sprintLatched;
        sprintImg.color = sprintLatched ? On : Idle;
        if (joyId < 0)
        {
            joyBase.position = joyHome;
            joyKnob.position = joyHome;
        }
    }

    void LateUpdate()
    {
        GameInput.TouchJump = false;
        GameInput.TouchNextTool = false;
    }

    void Begin(Touch t)
    {
        Vector2 p = t.position;
        if (Hit(jumpBtn, p)) { GameInput.TouchJump = true; return; }
        if (Hit(useBtn, p)) { useId = t.fingerId; GameInput.TouchUseHeld = true; return; }
        if (Hit(sprintBtn, p)) { sprintLatched = !sprintLatched; return; }
        if (Hit(toolBtn, p)) { GameInput.TouchNextTool = true; return; }
        if (p.x < Screen.width * 0.4f && joyId < 0)
        {
            joyId = t.fingerId;
            joyOrigin = p;
            joyBase.position = p;
            joyKnob.position = p;
            return;
        }
        if (lookId < 0)
        {
            lookId = t.fingerId;
            lastLook = p;
        }
    }

    void Hold(Touch t)
    {
        if (t.fingerId == joyId)
        {
            Vector2 off = Vector2.ClampMagnitude(t.position - joyOrigin, joyRadius);
            GameInput.TouchMove = off / joyRadius;
            joyKnob.position = joyOrigin + off;
        }
        else if (t.fingerId == lookId)
        {
            Vector2 d = t.position - lastLook;
            lastLook = t.position;
            GameInput.TouchLook += d * 0.11f;
        }
    }

    void End(Touch t)
    {
        if (t.fingerId == joyId)
        {
            joyId = -1;
            GameInput.TouchMove = Vector2.zero;
        }
        else if (t.fingerId == lookId)
        {
            lookId = -1;
        }
        else if (t.fingerId == useId)
        {
            useId = -1;
            GameInput.TouchUseHeld = false;
        }
    }
}
