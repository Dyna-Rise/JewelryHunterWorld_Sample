using UnityEngine;

public class ScoreItem : MonoBehaviour
{
    [Header("対象となるItemDataファイル")]
    public ItemData itemdata;

    private void Start()
    {
        GetComponent<SpriteRenderer>().sprite = itemdata.itemSprite;
    }
}
