using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Shows the player's hearts. Put on an empty UI object with a Horizontal Layout Group.
public class HeartsUI : MonoBehaviour
{
    public PlayerHealth player;
    public Image heartPrefab;
    public Sprite fullHeart;
    public Sprite emptyHeart;
    [Tooltip("Used when you have no heart sprites yet: full hearts red, empty ones dark.")]
    public Color fullColor = new Color(0.85f, 0.1f, 0.15f);
    public Color emptyColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);

    readonly List<Image> hearts = new List<Image>();

    void Start()
    {
        if (!player)
        {
            var p = GameObject.FindWithTag("Player");
            if (p) player = p.GetComponent<PlayerHealth>();
        }
        if (!player) return;
        player.OnHeartsChanged += Refresh;
        Refresh(player.Hearts, player.MaxHearts);
    }

    void OnDestroy()
    {
        if (player) player.OnHeartsChanged -= Refresh;
    }

    void Refresh(int current, int max)
    {
        while (hearts.Count < max) hearts.Add(Instantiate(heartPrefab, transform));
        for (int i = 0; i < hearts.Count; i++)
        {
            hearts[i].gameObject.SetActive(i < max);
            bool full = i < current;
            Sprite sprite = full ? fullHeart : emptyHeart;
            if (sprite) { hearts[i].sprite = sprite; hearts[i].color = Color.white; }
            else hearts[i].color = full ? fullColor : emptyColor;
        }
    }
}
