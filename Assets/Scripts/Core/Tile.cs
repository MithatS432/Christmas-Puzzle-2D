using UnityEngine;
using System.Collections;

public class Tile : MonoBehaviour
{
    public TileType type;
    public int x;
    public int y;
    public bool isSpecial;

    private Vector2 mouseDownPos;
    private PuzzleManager puzzleManager;
    private bool isMoving;
    public bool IsMoving => isMoving;


    public void Init(int gridX, int gridY)
    {
        x = gridX;
        y = gridY;
        puzzleManager = Object.FindFirstObjectByType<PuzzleManager>();
    }

    private void OnMouseDown()
    {
        if (isMoving || puzzleManager.IsResolving)
            return;
        mouseDownPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
    }

    private void OnMouseUp()
    {
        if (isMoving || puzzleManager.IsResolving)
            return;

        Vector2 mouseUpPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mouseUpPos - mouseDownPos;

        if (dir.magnitude < 0.2f) return;

        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            if (dir.x > 0)
                puzzleManager.TrySwap(x, y, x + 1, y);
            else
                puzzleManager.TrySwap(x, y, x - 1, y);
        }
        else
        {
            if (dir.y > 0)
                puzzleManager.TrySwap(x, y, x, y + 1);
            else
                puzzleManager.TrySwap(x, y, x, y - 1);
        }
    }

    public void MoveTo(Vector3 targetPos)
    {
        StartCoroutine(MoveCoroutine(targetPos));
    }

    private IEnumerator MoveCoroutine(Vector3 target)
    {
        isMoving = true;

        Vector3 start = transform.position;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * 6f;
            transform.position = Vector3.Lerp(start, target, t);
            yield return null;
        }

        transform.position = target;
        isMoving = false;
    }
}
