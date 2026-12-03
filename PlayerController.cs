using System;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public const float WalkSpeed = 3.8f;
    public const float RunSpeed = 7f;
    const float Gravity = -24f;
    const float JumpSpeed = 7.6f;

    public CharacterBody Body;
    public event Action<float> Landed;

    CharacterController cc;
    Transform camRoot;
    float yaw;
    float pitch;
    float vy;
    Vector3 planar;
    bool wasGrounded = true;

    public bool Grounded { get; private set; }
    public bool Running { get; private set; }
    public float HorizontalSpeed { get; private set; }
    public float VerticalSpeed { get { return vy; } }

    public void Init(CharacterController controller, Transform cameraRoot)
    {
        cc = controller;
        camRoot = cameraRoot;
        Grounded = true;
        if (!GameInput.TouchMode)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        UpdateCursor();
        bool active = GameInput.TouchMode || Cursor.lockState == CursorLockMode.Locked;

        Vector2 look = active ? GameInput.Look : Vector2.zero;
        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        camRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector2 mv = active ? GameInput.Move : Vector2.zero;
        Running = GameInput.Sprint && mv.sqrMagnitude > 0.01f;
        float speed = Running ? RunSpeed : WalkSpeed;
        Vector3 wish = (transform.right * mv.x + transform.forward * mv.y) * speed;
        planar = Vector3.MoveTowards(planar, wish, (Grounded ? 45f : 12f) * Time.deltaTime);

        if (Grounded && vy < 0f) vy = -2f;
        if (Grounded && active && GameInput.JumpDown) vy = JumpSpeed;
        vy += Gravity * Time.deltaTime;

        float before = vy;
        cc.Move((planar + Vector3.up * vy) * Time.deltaTime);
        bool g = cc.isGrounded;
        if (g && !wasGrounded && before < -3f && Landed != null) Landed(-before);
        wasGrounded = g;
        Grounded = g;

        Vector3 v = cc.velocity;
        HorizontalSpeed = new Vector3(v.x, 0f, v.z).magnitude;
        if (Body != null) Body.Tick(HorizontalSpeed, Grounded, Running);
    }

    void UpdateCursor()
    {
        if (GameInput.TouchMode) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
