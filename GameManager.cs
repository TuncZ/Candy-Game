using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.SceneManagement;
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    [Header("Grid Boyutu")]
    public int width = 10;
    public int height = 20;

    [Header("Yerleşim")]
    public float cellSize = 1f;       // Hücre aralığı (1 iyidir)
    public Vector2 origin = Vector2.zero; // Grid başlangıç noktası (0,0 kalsın istersen)

    [Header("Bloklar")]
    public GameObject[] blockPrefabs;

    private GameObject[,] grid;       // [x,y] -> o konumdaki blok
    private Block firstSelected = null;

    public int maxMoves = 20;
    private int currentMoves;
    [Header("Game Over UI")]
    public GameObject gameOverPanel; // Inspector’dan atayacağız
    [Header("UI")]
    public TMP_Text movesText;
    public TMP_Text messageText;

    bool AreAdjacent(Block a, Block b)
    {
        int dx = Mathf.Abs(a.gridPos.x - b.gridPos.x);
        int dy = Mathf.Abs(a.gridPos.y - b.gridPos.y);

        // Yan yana ya da üst üste (çapraz değil)
        return (dx == 1 && dy == 0) || (dx == 0 && dy == 1);
    }


    void Start()
    {
        if (messageText != null)
            messageText.text = ""; // başta boş

        currentMoves = maxMoves;
        UpdateMovesUI();

        // Paneli oyun başında kapalı yap
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // Kamerayı ortala
        Camera.main.orthographic = true;
        Camera.main.orthographicSize = height * 0.5f + 1f;
        Camera.main.transform.position = new Vector3(
            origin.x + (width - 1) * 0.5f * cellSize,
            origin.y + (height - 1) * 0.5f * cellSize,
            -10f
        );

        grid = new GameObject[width, height];
        FillGridRandom();
        StartCoroutine(ResolveBoard());
    }

    void Update()
    {
        HandleClickOrTouch();
    }

    void UpdateMovesUI()
    {
        if (movesText != null)
            movesText.text = "Kalan Hamle: " + currentMoves;
    }
    void ShowMessage(string msg)
    {
        if (messageText != null)
        {
            messageText.text = msg;
            if (!string.IsNullOrEmpty(msg))
                StartCoroutine(ClearMessageAfterDelay(1f)); // 2 saniye sonra temizle
        }
    }

    IEnumerator ClearMessageAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (messageText != null)
            messageText.text = "";
    }


    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void HandleClickOrTouch()
    {
        // Mouse
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            DetectBlockClick(worldPos);
        }

        // Touch
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(Touchscreen.current.primaryTouch.position.ReadValue());
            DetectBlockClick(worldPos);
        }
    }

    void DetectBlockClick(Vector2 worldPos)
    {
        RaycastHit2D hit = Physics2D.Raycast(worldPos, Vector2.zero);

        if (hit.collider != null)
        {
            Block block = hit.collider.GetComponent<Block>();
            if (block != null)
            {
                SelectBlock(block);
            }
        }
    }
    public void SelectBlock(Block block)
    {
        if (currentMoves <= 0)
        {
            ShowMessage("Hamle hakkı bitti!");
            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);
        } 
       

        if (firstSelected == null)
        {
            firstSelected = block;
            block.Highlight(true);
        }
        else if (firstSelected == block)
        {
            // Aynı blok → iptal
            firstSelected.Highlight(false);
            firstSelected = null;
        }
        else
        {
            if (AreAdjacent(firstSelected, block))
            {
                // Geçici swap
                SwapBlocks(firstSelected, block);

                var matches = FindMatches();

                if (matches.Count > 0)
                {
                    // ✅ Geçerli hamle → sadece eşleşme varsa azalt
                    currentMoves--;
                    UpdateMovesUI();

                    ShowMessage(""); // önceki mesajı temizle
                    StartCoroutine(ResolveBoard());
                }
                else
                {
                    // ❌ Eşleşme yok → geri al
                    SwapBlocks(firstSelected, block);
                    ShowMessage("Hamle geçersiz: Eşleşme olmadı!");
                }

                firstSelected.Highlight(false);
                firstSelected = null;
            }
            else
            {
                ShowMessage("Seçilen bloklar bitişik değil!");
                firstSelected.Highlight(false);
                firstSelected = null;
            }
        }
    }




    // === Swap ===
    void SwapBlocks(Block a, Block b)
    {

       
        // Grid pozisyonlarını değiştir
        Vector2Int posA = a.gridPos;
        Vector2Int posB = b.gridPos;

        grid[posA.x, posA.y] = b.gameObject;
        grid[posB.x, posB.y] = a.gameObject;

        a.gridPos = posB;
        b.gridPos = posA;

        a.transform.position = GridToWorld(posB.x, posB.y);
        b.transform.position = GridToWorld(posA.x, posA.y);
    }

    // === Genel Akış ===
    IEnumerator ResolveBoard()
    {
        while (true)
        {
            var matches = FindMatches();
            if (matches.Count == 0)
                break;

            RemoveMatches(matches);
            CollapseColumns();
            FillEmptyWithNewBlocks();

            // Basit sürüm: anında çöz. (İstersen .1f bekleyebilirsin)
            yield return null;
        }
    }

    // === Grid Doldurma ===
    void FillGridRandom()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                SpawnRandomBlockAt(x, y);
            }
        }
    }

    void SpawnRandomBlockAt(int x, int y)
    {
        int randomIndex = Random.Range(0, blockPrefabs.Length);
        var prefab = blockPrefabs[randomIndex];
        Vector3 worldPos = GridToWorld(x, y);
        GameObject go = Instantiate(prefab, worldPos, Quaternion.identity, transform);
        var block = go.GetComponent<Block>();
        if (block == null) block = go.AddComponent<Block>();
        block.Init(randomIndex, new Vector2Int(x, y), worldPos);
        grid[x, y] = go;
    }

    // === Eşleşmeleri Bul ===
    HashSet<Vector2Int> FindMatches()
    {
        var matched = new HashSet<Vector2Int>();

        // Yatay tarama
        for (int y = 0; y < height; y++)
        {
            int x = 0;
            while (x < width)
            {
                var b = GetBlock(x, y);
                if (b == null) { x++; continue; }

                int run = 1;
                for (int i = x + 1; i < width; i++)
                {
                    var nb = GetBlock(i, y);
                    if (nb != null && nb.type == b.type) run++;
                    else break;
                }

                if (run >= 3)
                {
                    for (int k = 0; k < run; k++)
                        matched.Add(new Vector2Int(x + k, y));
                }
                x += run;
            }
        }

        // Dikey tarama
        for (int x = 0; x < width; x++)
        {
            int y = 0;
            while (y < height)
            {
                var b = GetBlock(x, y);
                if (b == null) { y++; continue; }

                int run = 1;
                for (int j = y + 1; j < height; j++)
                {
                    var nb = GetBlock(x, j);
                    if (nb != null && nb.type == b.type) run++;
                    else break;
                }

                if (run >= 3)
                {
                    for (int k = 0; k < run; k++)
                        matched.Add(new Vector2Int(x, y + k));
                }
                y += run;
            }
        }

        return matched;
    }

    // === Eşleşenleri Sil ===
    void RemoveMatches(HashSet<Vector2Int> matches)
    {
        foreach (var pos in matches)
        {
            if (InBounds(pos.x, pos.y) && grid[pos.x, pos.y] != null)
            {
                Destroy(grid[pos.x, pos.y]);
                grid[pos.x, pos.y] = null;
            }
        }
    }

    // === Kolonları Aşağı İndir ===
    void CollapseColumns()
    {
        for (int x = 0; x < width; x++)
        {
            int writeY = 0; // Aşağıdan itibaren dolduracağımız satır

            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] != null)
                {
                    if (y != writeY)
                    {
                        // Bloğu aşağı taşı
                        grid[x, writeY] = grid[x, y];
                        grid[x, y] = null;

                        var block = grid[x, writeY].GetComponent<Block>();
                        block.gridPos = new Vector2Int(x, writeY);
                        grid[x, writeY].transform.position = GridToWorld(x, writeY);
                    }
                    writeY++;
                }
            }
            // writeY'den yukarısı boş kaldı
        }
    }

    // === Boşları Üstten Yeni Bloklarla Doldur ===
    void FillEmptyWithNewBlocks()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = height - 1; y >= 0; y--)
            {
                if (grid[x, y] == null)
                {
                    SpawnRandomBlockAt(x, y);
                }
            }
        }
    }

    // === Yardımcılar ===
    Block GetBlock(int x, int y)
    {
        if (!InBounds(x, y) || grid[x, y] == null) return null;
        return grid[x, y].GetComponent<Block>();
    }

    bool InBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

    Vector3 GridToWorld(int x, int y)
    {
        return new Vector3(origin.x + x * cellSize, origin.y + y * cellSize, 0f);
    }

    // İstersen test için Space'e basınca tekrar çöz
    
}
