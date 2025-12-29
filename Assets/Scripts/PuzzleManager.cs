using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using TMPro;


public class PuzzleManager : MonoBehaviour
{
    [Header("Grid Settings")]
    public int width = 8;
    public int height = 8;
    public float tileSize = 1f;
    public bool IsResolving => isResolving;
    private bool isResolving = false;

    [Header("Visual Settings")]
    public float spacing = 0.15f;

    private Vector2 gridOffset;

    [Header("UI")]
    public TMP_Text levelText;
    public TMP_Text movesText;
    public TMP_Text scoreText;
    [SerializeField] private GameObject gameOverPanel;


    [Header("Game Values")]
    public int level = 1;
    public int moves = 15;
    public int score = 0;

    public int scorePerTile = 5;
    public int targetScore = 500;
    private int resolveComboCount = 0;
    private bool isGameOver = false;






    [Header("Normal Tile Prefabs")]
    public GameObject[] normalTilePrefabs;

    private Tile[,] grid;
    private List<(Vector2Int pos, TileType type)> pendingSpecials
        = new List<(Vector2Int, TileType)>();

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip matchClip;
    [SerializeField] private AudioClip rocketClip;
    [SerializeField] private AudioClip colorBombClip;
    [SerializeField] private AudioClip areaBombClip;
    public AudioClip gameOverClip;

    [Header("Effects")]
    [SerializeField] private GameObject matchEffectPrefab;

    [Header("Special Tile Prefabs")]
    public GameObject rocketPrefab;
    public GameObject colorBombPrefab;
    public GameObject areaBombPrefab;

    [Header("UI Effects")]
    [SerializeField] private UIEffectsManager uiEffectsManager;





    private void Start()
    {
        CreateGrid();

        while (HasMatch())
        {
            ClearGrid();
            CreateGrid();
        }
        UpdateUI();

    }

    private void CreateGrid()
    {
        float totalWidth = (width - 1) * (tileSize + spacing);
        float totalHeight = (height - 1) * (tileSize + spacing);

        gridOffset = new Vector2(-totalWidth / 2f, -totalHeight / 2f);

        grid = new Tile[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                SpawnTile(x, y);
            }
        }
    }

    private void ClearGrid()
    {
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
    }

    private void SpawnTile(int x, int y)
    {
        GameObject prefab =
            normalTilePrefabs[Random.Range(0, normalTilePrefabs.Length)];

        float offsetX = (width - 1) * tileSize / 2f;
        float offsetY = (height - 1) * tileSize / 2f;

        Vector3 pos = new Vector3(
      x * (tileSize + spacing) + gridOffset.x,
      y * (tileSize + spacing) + gridOffset.y,
      0
 );


        GameObject tileObj = Instantiate(prefab, pos, Quaternion.identity, transform);

        Tile tile = tileObj.GetComponent<Tile>();
        tile.Init(x, y);

        grid[x, y] = tile;
    }


    public void TrySwap(int x1, int y1, int x2, int y2)
    {
        if (moves <= 0 || isResolving || isGameOver) return;

        if (!IsInsideGrid(x2, y2))
            return;

        Tile a = grid[x1, y1];
        Tile b = grid[x2, y2];

        if (a == null || b == null)
            return;

        SwapTiles(a, b);
        if (a.type == TileType.AreaBomb || b.type == TileType.AreaBomb)
        {
            StartCoroutine(ResolveSpecialSwap(a, b));
            moves--;
            UpdateUI();
            return;
        }

        if (a.type == TileType.ColorBomb || b.type == TileType.ColorBomb)
        {
            StartCoroutine(ResolveColorBomb(a, b));
            moves--;
            UpdateUI();
            return;
        }

        moves--;
        UpdateUI();


        if (!HasMatch())
        {
            SwapTiles(a, b);
        }
        else
        {
            StartCoroutine(ResolveRoutine());
        }
        CheckGameOver();

        if (a.type == TileType.Rocket || b.type == TileType.Rocket)
        {
            StartCoroutine(ResolveRocketSwap(a, b));
            return;
        }

    }

    private IEnumerator ResolveSpecialSwap(Tile a, Tile b)
    {
        if (isGameOver) yield break;
        isResolving = true;

        yield return new WaitForSeconds(0.15f);

        if (a.type == TileType.AreaBomb)
            ExplodeAreaBomb(a);

        if (b.type == TileType.AreaBomb)
            ExplodeAreaBomb(b);

        yield return new WaitForSeconds(0.2f);

        ApplyGravity();
        yield return new WaitUntil(() => !AnyTileMoving());

        RefillGrid();
        yield return new WaitUntil(() => !AnyTileMoving());

        isResolving = false;
    }

    private IEnumerator ResolveRocketSwap(Tile a, Tile b)
    {
        if (isGameOver) yield break;
        isResolving = true;

        yield return new WaitForSeconds(0.1f);

        if (a.type == TileType.Rocket)
            ExplodeRocket(a);
        else
            ExplodeRocket(b);

        yield return new WaitUntil(() => !AnyTileMoving());

        ApplyGravity();
        yield return new WaitUntil(() => !AnyTileMoving());

        RefillGrid();
        yield return new WaitUntil(() => !AnyTileMoving());

        SpawnPendingSpecials();

        isResolving = false;
    }


    private void SwapTiles(Tile a, Tile b)
    {
        grid[a.x, a.y] = b;
        grid[b.x, b.y] = a;

        int ax = a.x;
        int ay = a.y;

        a.x = b.x;
        a.y = b.y;
        b.x = ax;
        b.y = ay;

        a.MoveTo(GetWorldPosition(a.x, a.y));
        b.MoveTo(GetWorldPosition(b.x, b.y));
    }


    public Vector3 GetWorldPosition(int x, int y)
    {
        return new Vector3(
            x * (tileSize + spacing) + gridOffset.x,
            y * (tileSize + spacing) + gridOffset.y,
            0
        );
    }



    private IEnumerator ResolveRoutine()
    {
        if (isGameOver) yield break;
        isResolving = true;

        yield return new WaitForSeconds(0.1f);

        List<List<Tile>> groups = FindMatchGroups();

        if (groups.Count == 0)
        {
            isResolving = false;
            yield break;
        }
        resolveComboCount++;

        if (uiEffectsManager != null)
        {
            uiEffectsManager.OnCombo(resolveComboCount);
        }


        audioSource.PlayOneShot(matchClip);

        int destroyedCount = 0;

        foreach (var group in groups)
        {
            Tile areaBomb = group.Find(t => t.type == TileType.AreaBomb);
            if (areaBomb != null)
            {
                ExplodeAreaBomb(areaBomb);
                continue;
            }

            bool containsRocket = false;
            Tile rocketTile = null;

            foreach (Tile t in group)
            {
                if (t.type == TileType.Rocket)
                {
                    containsRocket = true;
                    rocketTile = t;
                    break;
                }
            }

            if (containsRocket)
            {
                ExplodeRocket(rocketTile);
                continue;
            }

            TileType specialType = TileType.Candy;
            bool willCreateSpecial = false;

            if (group.Count >= 6)
            {
                specialType = TileType.AreaBomb;
                willCreateSpecial = true;
            }
            else if (group.Count == 5)
            {
                specialType = TileType.ColorBomb;
                willCreateSpecial = true;
            }
            else if (group.Count == 4)
            {
                specialType = TileType.Rocket;
                willCreateSpecial = true;
            }


            Vector2Int specialPos = Vector2Int.zero;

            if (willCreateSpecial)
            {
                Tile origin = group[0];
                specialPos = new Vector2Int(origin.x, origin.y);
            }

            foreach (Tile t in group)
            {
                destroyedCount++;
                grid[t.x, t.y] = null;
                Destroy(t.gameObject);
            }

            if (willCreateSpecial)
            {
                pendingSpecials.Add((specialPos, specialType));
            }
        }

        score += destroyedCount * scorePerTile;
        CheckLevelComplete();
        UpdateUI();

        yield return new WaitForSeconds(0.2f);

        ApplyGravity();
        yield return new WaitUntil(() => !AnyTileMoving());

        RefillGrid();
        yield return new WaitUntil(() => !AnyTileMoving());

        SpawnPendingSpecials();
        yield return new WaitUntil(() => !AnyTileMoving());

        StartCoroutine(ResolveRoutine());

        if (!HasMatch())
        {
            resolveComboCount = 0;
            isResolving = false;
        }


    }



    private bool IsInsideGrid(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    private bool HasMatch()
    {
        return FindAllMatches().Count > 0;
    }

    private List<Tile> FindAllMatches()
    {
        List<Tile> matches = new List<Tile>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width - 2; x++)
            {
                Tile a = grid[x, y];
                Tile b = grid[x + 1, y];
                Tile c = grid[x + 2, y];

                if (a != null && b != null && c != null &&
                    a.type == b.type && b.type == c.type)
                {
                    if (!matches.Contains(a)) matches.Add(a);
                    if (!matches.Contains(b)) matches.Add(b);
                    if (!matches.Contains(c)) matches.Add(c);
                }
            }
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height - 2; y++)
            {
                Tile a = grid[x, y];
                Tile b = grid[x, y + 1];
                Tile c = grid[x, y + 2];

                if (a != null && b != null && c != null &&
                    a.type == b.type && b.type == c.type)
                {
                    if (!matches.Contains(a)) matches.Add(a);
                    if (!matches.Contains(b)) matches.Add(b);
                    if (!matches.Contains(c)) matches.Add(c);
                }
            }
        }

        return matches;
    }

    private void ApplyGravity()
    {
        if (isGameOver) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] == null)
                {
                    for (int aboveY = y + 1; aboveY < height; aboveY++)
                    {
                        if (grid[x, aboveY] != null)
                        {
                            Tile fallingTile = grid[x, aboveY];

                            grid[x, y] = fallingTile;
                            grid[x, aboveY] = null;

                            fallingTile.x = x;
                            fallingTile.y = y;

                            fallingTile.MoveTo(GetWorldPosition(x, y));
                            break;
                        }
                    }
                }
            }
        }
    }


    private void RefillGrid()
    {
        if (isGameOver) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] == null)
                {
                    GameObject prefab =
                        normalTilePrefabs[Random.Range(0, normalTilePrefabs.Length)];

                    Vector3 spawnPos = GetWorldPosition(x, height + 1);

                    GameObject tileObj = Instantiate(prefab, spawnPos, Quaternion.identity, transform);

                    Tile tile = tileObj.GetComponent<Tile>();
                    tile.Init(x, y);

                    grid[x, y] = tile;
                    tile.MoveTo(GetWorldPosition(x, y));
                }
            }
        }
    }

    private void SpawnPendingSpecials()
    {
        if (isGameOver) return;

        foreach (var data in pendingSpecials)
        {
            int x = data.pos.x;
            int y = data.pos.y;

            if (grid[x, y] != null)
                Destroy(grid[x, y].gameObject);

            CreateSpecialAt(x, y, data.type);
        }

        pendingSpecials.Clear();
    }


    private void UpdateUI()
    {
        levelText.text = level.ToString();
        movesText.text = moves.ToString();
        scoreText.text = score.ToString();
    }
    private void CheckGameOver()
    {
        if (moves <= 0)
        {
            isGameOver = true;
            audioSource.PlayOneShot(gameOverClip);
            ShowGameOver();
        }
    }


    private void ShowGameOver()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void RestartLevel()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        isGameOver = false;
        moves = 15;
        score = 0;

        ClearGrid();
        CreateGrid();
        UpdateUI();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void CheckLevelComplete()
    {
        if (score >= targetScore)
        {
            level++;
            moves = 15;
            score = 0;

            if (uiEffectsManager != null)
                uiEffectsManager.OnLevelComplete();

            ShuffleGrid();
            UpdateUI();
        }
    }

    private void ShuffleGrid()
    {
        List<Tile> allTiles = new List<Tile>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] != null)
                    allTiles.Add(grid[x, y]);
            }
        }

        foreach (Tile tile in allTiles)
        {
            int newX = Random.Range(0, width);
            int newY = Random.Range(0, height);

            if (grid[newX, newY] == null)
            {
                grid[tile.x, tile.y] = null;

                tile.x = newX;
                tile.y = newY;

                grid[newX, newY] = tile;
                tile.MoveTo(GetWorldPosition(newX, newY));
            }
        }
    }



    private List<List<Tile>> FindMatchGroups()
    {
        List<List<Tile>> groups = new List<List<Tile>>();
        bool[,] visited = new bool[width, height];

        foreach (Tile t in FindAllMatches())
        {
            if (visited[t.x, t.y]) continue;

            List<Tile> group = new List<Tile>();
            FloodFill(t, t.type, visited, group);

            if (group.Count >= 3)
                groups.Add(group);
        }

        return groups;
    }
    private void FloodFill(Tile start, TileType type, bool[,] visited, List<Tile> group)
    {
        Stack<Tile> stack = new Stack<Tile>();
        stack.Push(start);

        while (stack.Count > 0)
        {
            Tile t = stack.Pop();
            if (visited[t.x, t.y]) continue;

            visited[t.x, t.y] = true;
            group.Add(t);

            CheckNeighbor(t.x + 1, t.y);
            CheckNeighbor(t.x - 1, t.y);
            CheckNeighbor(t.x, t.y + 1);
            CheckNeighbor(t.x, t.y - 1);

            void CheckNeighbor(int nx, int ny)
            {
                if (!IsInsideGrid(nx, ny)) return;
                Tile n = grid[nx, ny];
                if (n != null && !visited[nx, ny] && n.type == type)
                    stack.Push(n);
            }
        }
    }



    private void CreateSpecial(Tile origin, TileType specialType)
    {
        if (origin == null) return;

        GameObject prefab = null;

        if (specialType == TileType.Rocket)
            prefab = rocketPrefab;
        else if (specialType == TileType.ColorBomb)
            prefab = colorBombPrefab;
        else if (specialType == TileType.AreaBomb)
            prefab = areaBombPrefab;

        if (prefab == null)
        {
            Debug.LogError("Special prefab not assigned: " + specialType);
            return;
        }

        Vector3 pos = GetWorldPosition(origin.x, origin.y);

        GameObject obj = Instantiate(prefab, pos, Quaternion.identity, transform);

        Tile tile = obj.GetComponent<Tile>();
        if (tile == null)
        {
            Debug.LogError("Tile component missing on prefab: " + prefab.name);
            Destroy(obj);
            return;
        }

        tile.type = specialType;
        tile.Init(origin.x, origin.y);

        grid[origin.x, origin.y] = tile;
    }


    private bool AnyTileMoving()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] != null && grid[x, y].IsMoving)
                    return true;
            }
        }
        return false;
    }
    private void CreateSpecialAt(int x, int y, TileType type)
    {
        Vector3 pos = GetWorldPosition(x, y);

        GameObject prefab = null;

        if (type == TileType.Rocket) prefab = rocketPrefab;
        else if (type == TileType.ColorBomb) prefab = colorBombPrefab;
        else if (type == TileType.AreaBomb) prefab = areaBombPrefab;

        GameObject obj = Instantiate(prefab, pos, Quaternion.identity, transform);

        Tile tile = obj.GetComponent<Tile>();
        tile.type = type;
        tile.Init(x, y);

        grid[x, y] = tile;
    }


    private void ExplodeRocket(Tile rocket)
    {
        int x = rocket.x;
        int y = rocket.y;

        if (audioSource != null && rocketClip != null)
            audioSource.PlayOneShot(rocketClip);

        for (int i = 0; i < width; i++)
        {
            if (grid[i, y] != null)
            {
                Destroy(grid[i, y].gameObject);
                grid[i, y] = null;
                score += scorePerTile;
            }
        }

        for (int j = 0; j < height; j++)
        {
            if (grid[x, j] != null)
            {
                Destroy(grid[x, j].gameObject);
                grid[x, j] = null;
                score += scorePerTile;
            }
        }
        UpdateUI();

    }


    private IEnumerator ResolveColorBomb(Tile a, Tile b)
    {
        if (isGameOver) yield break;
        isResolving = true;

        Tile colorBomb = a.type == TileType.ColorBomb ? a : b;
        Tile other = colorBomb == a ? b : a;

        if (audioSource != null && colorBombClip != null)
            audioSource.PlayOneShot(colorBombClip);

        grid[colorBomb.x, colorBomb.y] = null;
        Destroy(colorBomb.gameObject);

        if (other.type == TileType.ColorBomb)
        {
            ClearWholeGrid();
        }
        else
        {
            ClearAllOfType(other.type);
        }
        UpdateUI();

        yield return new WaitForSeconds(0.2f);

        ApplyGravity();
        yield return new WaitUntil(() => !AnyTileMoving());

        RefillGrid();
        yield return new WaitUntil(() => !AnyTileMoving());

        isResolving = false;
    }


    private void ClearAllOfType(TileType type)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] != null && grid[x, y].type == type)
                {
                    Destroy(grid[x, y].gameObject);
                    grid[x, y] = null;
                    score += scorePerTile;
                }
            }
        }
    }

    private void ClearWholeGrid()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] != null)
                {
                    Destroy(grid[x, y].gameObject);
                    grid[x, y] = null;
                    score += scorePerTile;
                }
            }
        }
    }


    private void ExplodeAreaBomb(Tile bomb)
    {
        int centerX = bomb.x;
        int centerY = bomb.y;
        if (audioSource != null && areaBombClip != null)
            audioSource.PlayOneShot(areaBombClip);

        for (int dx = -2; dx <= 2; dx++)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                int nx = centerX + dx;
                int ny = centerY + dy;

                if (!IsInsideGrid(nx, ny))
                    continue;

                if (grid[nx, ny] != null)
                {
                    Destroy(grid[nx, ny].gameObject);
                    grid[nx, ny] = null;
                    score += scorePerTile;
                }
                UpdateUI();

            }
        }
    }

}
