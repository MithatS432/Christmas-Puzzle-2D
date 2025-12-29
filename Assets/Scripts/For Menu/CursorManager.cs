using UnityEngine;

public class CursorManager : MonoBehaviour
{
    public Texture2D cursorTexture;
    public Vector2 hotSpot = Vector2.zero;

    void Start()
    {
        UnityEngine.Cursor.SetCursor(cursorTexture, hotSpot, CursorMode.Auto);
    }
}
