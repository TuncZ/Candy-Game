using UnityEngine;

public class Block : MonoBehaviour
{
    public int type;
    public Vector2Int gridPos;

    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Init(int type, Vector2Int pos, Vector3 worldPos)
    {
        this.type = type;
        this.gridPos = pos;
        transform.position = worldPos;
        name = $"Block_{pos.x}_{pos.y}_T{type}";
    }

    void OnMouseDown()
    {
        // Oyuncu bu bloğa tıkladı → GameManager'a haber ver
        Debug.Log("Tıklandı!");
        GameManager.Instance.SelectBlock(this);
    }

    public void Highlight(bool on)
    {
        if (sr != null)
            sr.color = on ? Color.yellow : Color.white;
    }
}
