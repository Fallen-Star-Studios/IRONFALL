using UnityEngine;
using UnityEngine.UI;

public class Hud : MonoBehaviour
{
    ToolHolder tools;
    Text toolName;
    Text hint;
    Text debug;
    FirstPersonHands hands;

    public void Init(ToolHolder holder, FirstPersonHands handsRef)
    {
        tools = holder;
        hands = handsRef;
        float s = Ui.Scale;
        var canvas = Ui.CreateCanvas("Hud", 10);
        canvas.transform.SetParent(transform, false);
        Ui.MakeImage(canvas.transform, "Crosshair", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 6f * s, new Color(1f, 1f, 1f, 0.8f), Ui.Circle);
        toolName = Ui.MakeLabel(canvas.transform, "ToolName", new Vector2(0.5f, 0f), new Vector2(0f, 40f * s), new Vector2(400f, 40f) * s, "", Mathf.RoundToInt(24f * s), TextAnchor.MiddleCenter, Color.white);
        hint = Ui.MakeLabel(canvas.transform, "Hint", new Vector2(0f, 1f), new Vector2(250f, -40f) * s, new Vector2(480f, 40f) * s, "WASD move   Shift run   Space jump   Click use   1-2 / Q / Scroll tool   Esc cursor", Mathf.RoundToInt(14f * s), TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.75f));
        debug = Ui.MakeLabel(canvas.transform, "Debug", new Vector2(0f, 1f), new Vector2(520f, -110f) * s, new Vector2(1000f, 60f) * s, "", Mathf.RoundToInt(13f * s), TextAnchor.MiddleLeft, new Color(1f, 1f, 0.4f, 1f));
    }

    void Update()
    {
        toolName.text = tools.Current != null ? tools.Current.Name : "Hands";
        hint.enabled = !GameInput.TouchMode;
        debug.text = hands.DebugInfo();
    }
}
