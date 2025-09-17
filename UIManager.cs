using UnityEngine;
using UnityEngine.UI; // Eğer TextMeshPro kullanıyorsan bu satır yerine using TMPro; yaz
using TMPro;
public class MoveCounter : MonoBehaviour
{
    public int maxMoves = 20; // Toplam hak
    private int currentMoves;

    public TMP_Text moveLimitText; // Normal UI Text
    // Eğer TextMeshPro kullanıyorsan: public TextMeshProUGUI movesText;

    void Start()
    {
        currentMoves = maxMoves;
        UpdateUI();
    }

    public bool CanMove()
    {
        return currentMoves > 0;
    }

    public void RegisterMove()
    {
        if (currentMoves > 0)
        {
            currentMoves--;
            UpdateUI();

            if (currentMoves <= 0)
            {
                Debug.Log("Hamle hakkı bitti!");
                // burada oyunu bitirebilir veya restart menüsü açabilirsin
            }
        }
    }

    void UpdateUI()
    {
        moveLimitText.text = "Kalan Hamle: " + currentMoves;
    }
}
