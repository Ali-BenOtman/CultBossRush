using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Boss HP bar at the top of the screen. The fill Image must have Image Type = Filled.
public class BossHealthBar : MonoBehaviour
{
    public BossBase boss;
    public Image fill;
    public TMP_Text nameText;
    public GameObject root;

    void Start()
    {
        if (!boss) { if (root) root.SetActive(false); return; }
        if (nameText) nameText.text = boss.displayName;
        boss.OnHealthChanged += Refresh;
        boss.OnDefeated += Hide;
        Refresh(boss.Health, boss.maxHealth);
    }

    void OnDestroy()
    {
        if (!boss) return;
        boss.OnHealthChanged -= Refresh;
        boss.OnDefeated -= Hide;
    }

    void Refresh(int current, int max)
    {
        if (fill) fill.fillAmount = max > 0 ? (float)current / max : 0f;
    }

    void Hide()
    {
        if (root) root.SetActive(false);
    }
}
