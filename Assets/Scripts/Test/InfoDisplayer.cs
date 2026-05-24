using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class InfoDisplayer : MonoBehaviour
{
    private TextMeshProUGUI _tmp;

    private void Awake()
    {
        _tmp = GetComponent<TextMeshProUGUI>();
    }

    private void Update()
    {
        _tmp.text = $"Item 1: {ItemPool.Instance.ItemCount[ItemType.Item_1]}\nItem 2: {ItemPool.Instance.ItemCount[ItemType.Item_2]}";
    }
}