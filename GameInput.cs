using UnityEngine;

public static class GameInput
{
    public static bool TouchMode;
    public static Vector2 TouchMove;
    public static Vector2 TouchLook;
    public static bool TouchSprint;
    public static bool TouchJump;
    public static bool TouchUseHeld;
    public static bool TouchNextTool;

    public static Vector2 Move
    {
        get
        {
            if (TouchMode) return TouchMove;
            return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        }
    }

    public static Vector2 Look
    {
        get
        {
            if (TouchMode) return TouchLook;
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2.2f;
        }
    }

    public static bool Sprint
    {
        get { return TouchMode ? TouchSprint : Input.GetKey(KeyCode.LeftShift); }
    }

    public static bool JumpDown
    {
        get { return TouchMode ? TouchJump : Input.GetButtonDown("Jump"); }
    }

    public static bool UseHeld
    {
        get
        {
            if (TouchMode) return TouchUseHeld;
            return Input.GetMouseButton(0) && Cursor.lockState == CursorLockMode.Locked;
        }
    }

    public static bool NextTool
    {
        get { return TouchMode ? TouchNextTool : (Input.GetKeyDown(KeyCode.Q) || Input.mouseScrollDelta.y != 0f); }
    }

    public static int SlotKey()
    {
        for (int i = 0; i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
        return -1;
    }
}
