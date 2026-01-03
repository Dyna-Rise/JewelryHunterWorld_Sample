using UnityEngine;

public class SwitchAction : MonoBehaviour
{
    [Header("スイッチの対象となるブロック")]
    public GameObject targetMoveBlock;
    [Header("スイッチのイラスト")]
    public Sprite imageOff;
    public Sprite imageOn;
    [Header("スイッチが最初から押されているかフラグ")]
    public bool on = false; // スイッチの状態(true:押されている false:押されていない)

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (on)
        {
            GetComponent<SpriteRenderer>().sprite = imageOn;
        }
        else
        {
            GetComponent<SpriteRenderer>().sprite = imageOff;
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    // 接触開始
    void OnTriggerEnter2D(Collider2D col)
    {
        if (col.gameObject.tag == "Player")
        {
            if (on)
            {
                on = false;
                GetComponent<SpriteRenderer>().sprite = imageOff;
                MovingBlock movBlock = targetMoveBlock.GetComponent<MovingBlock>();
                movBlock.Stop();
            }
            else
            {
                on = true;
                GetComponent<SpriteRenderer>().sprite = imageOn;
                MovingBlock movBlock = targetMoveBlock.GetComponent<MovingBlock>();
                movBlock.Move();
            }
        }
    }
}
