using UnityEngine;
using UnityEngine.InputSystem;  // InputSystemを使うのに必要

public enum GameState           // ゲームの状態
{
    InGame,                     // ゲーム中
    GameClear,                  // ゲームクリア
    GameOver,                   // ゲームオーバー
    GameEnd,                    // ゲーム終了
}

public class PlayerController : MonoBehaviour
{
    Rigidbody2D rbody;              // Rigidbody2D型の変数
    float axisH = 0.0f;             // 入力
    [Header("スピード・ジャンプ力")]
    public float speed = 3.0f;      // 移動速度
    public float jump = 9.0f;       // ジャンプ力
    [Header("地面対象レイヤー")]
    public LayerMask groundLayer;   // 着地できるレイヤー
    bool goJump = false;            // ジャンプ開始フラグ
    bool onGround = false;          // 地面フラグ

    // アニメーション対応
    Animator animator; // アニメーター
    [Header("対象となるアニメーションクリップ名")]
    public string stopAnime;
    public string moveAnime;
    public string jumpAnime;
    public string goalAnime;
    public string deadAnime;
    string nowAnime = "";
    string oldAnime = "";

    // ゲームの状態
    public static GameState gameState;

    //カメラ制御
    [Header("カメラの追随限界となる座標")]
    public float camLeft = 0.0f;        // カメラ左スクロールリミット
    public float camRight = 0.0f;       // カメラ右スクロールリミット
    public float camTop = 0.0f;         // カメラ上スクロールリミット
    public float camBottom = 0.0f;      // カメラ下スクロールリミット

    // 多重スクロール
    [Header("サブスクリーンアイテム")]
    public GameObject subScreen;        // サブスクリーン

    // 強制スクロール
    [Header("カメラの強制スクロールフラグ")]
    public bool isForceScrollX = false;     // 強制スクロールフラグ
    public float forceScrollSpeedX = 0.5f;  // 1秒間で動かすX距離
    public bool isForceScrollY = false;     // Y軸強制スクロールフラグ
    public float forceScrollSpeedY = 0.5f;  // 1秒間で動かすY距離

    [Header("アイテムスコア")]
    public int score = 0;                   // スコア

    InputAction moveAction;                 // Moveアクション
    InputAction jumpAction;                 // Jumpアクション

    [Header("ダッシュ：最高速度・加速力・減速力")]
    public float dashSpeed = 6.0f;          // ダッシュ時の最高速度
    public float dashAcceleration = 10.0f;  // ダッシュ時の加速力
    public float brakeDeceleration = 20.0f; // ブレーキ時の減速力
    [Header("ブレーキの硬直時間")]
    public float brakeStunTime = 0.5f;      // ブレーキ後の硬直時間 (追加)
    private float brakeStunTimer = 0.0f;    // ブレーキ硬直タイマー (追加)

    [Header("ダッシュ開始時調整")]
    public float dashStartDecelerationFactor = 0.5f; // ダッシュ開始時の減速係数 (通常の移動速度に対する割合、例: 0.5なら半分の速度まで減速)

    private bool isDashing = false;         // ダッシュ中かどうか
    public float currentDashSpeed = 0.0f;  // 現在のダッシュ速度（加速・減速用）
    private float lastAxisH = 0.0f;         // 前回の水平入力方向 (ブレーキ判定用)
    private bool wasDashing = false;        // 前のフレームでダッシュしていたか (ダッシュ開始時の減速判定用)

    InputAction dashAction;                 // Dashアクションを追加


    // Submitアクションを受け取る
    void OnSubmit(InputValue value)
    {
        Debug.Log("OnSubmit");
        if (gameState != GameState.InGame)
        {
            GameManager gm = GameObject.FindFirstObjectByType<GameManager>();
            gm.GameEnd();
        }
    }

    void Start()
    {
        rbody = this.GetComponent<Rigidbody2D>();   // Rigidbody2Dを取ってくる
        animator = GetComponent<Animator>();        // Animator を取ってくる
        nowAnime = stopAnime;                       // 停止から開始する
        oldAnime = stopAnime;                       // 停止から開始する

        gameState = GameState.InGame;               // ゲーム中にする

        PlayerInput input = GetComponent<PlayerInput>();            // PlayerInput取得
        moveAction = input.currentActionMap.FindAction("Move");     // Moveアクション取得
        jumpAction = input.currentActionMap.FindAction("Jump");     // Jumpアクション取得
        
        dashAction = input.currentActionMap.FindAction("Dash");     // Dashアクション取得 (追加)

        InputActionMap uiMap = input.actions.FindActionMap("UI");   // UIアクションマップ取得
        uiMap.Disable();                                            // UIアクションマップ無効化

    }

    void Update()
    {
        //ステータスがInGameじゃなければ何もしない
        if (gameState != GameState.InGame)
        {
            return;
        }

        // 地上判定
        onGround = Physics2D.CircleCast(
            transform.position,    // 発射位置
            0.2f,                  // 円の半径
            Vector2.down,          // 発射方向
            0.0f,                  // 発射距離
            groundLayer);          // 検出するレイヤー

        // キャラクターをジャンプさせる
        //---- Input Manager ----
        //if (Input.GetButtonDown("Jump"))
        //{
        //    goJump = true; // ジャンプフラグを立てる
        //}
        //axisH = Input.GetAxisRaw("Horizontal");     //水平方向の入力をチェックする

        //---- Input System ----
        if (jumpAction.WasPressedThisFrame())
        {
            goJump = true; // ジャンプフラグを立てる
        }

        //axisH = moveAction.ReadValue<Vector2>().x;
        float currentAxisH = moveAction.ReadValue<Vector2>().x; //現在の水平方向を取得

        // 硬直タイマーの更新
        if (brakeStunTimer > 0)
        {
            brakeStunTimer -= Time.deltaTime;
            currentAxisH = 0.0f; // 硬直中は入力無効
        }

        // ダッシュキーの判定
        isDashing = dashAction.IsPressed();

        // ダッシュ開始時の減速処理
        if (isDashing && !wasDashing) // ダッシュキーを押し始めた瞬間
        {
            // 現在の速度を dashStartDecelerationFactor * speed まで減速させる
            currentDashSpeed = Mathf.Min(Mathf.Abs(rbody.linearVelocity.x), speed * dashStartDecelerationFactor);
            // 方向は維持
            currentDashSpeed *= Mathf.Sign(rbody.linearVelocity.x);
        }
        else if (isDashing && currentAxisH != 0) // ダッシュ中かつ移動入力あり
        {
            // 加速または減速（反対方向への切り替えがない場合）
            if (Mathf.Sign(currentAxisH) == Mathf.Sign(currentDashSpeed) || currentDashSpeed == 0)
            {
                currentDashSpeed = Mathf.Min(Mathf.Abs(currentDashSpeed) + dashAcceleration * Time.deltaTime, dashSpeed) * Mathf.Sign(currentAxisH);
            }
            else // 移動方向が逆になった場合（ブレーキ処理に委ねる）
            {
                // ここでは何もしないか、僅かに減速する程度にしておく
                // ブレーキ処理が優先されるため
            }
        }
        else if (!isDashing && currentDashSpeed != 0) // ダッシュをやめたら減速
        {
            currentDashSpeed = Mathf.MoveTowards(currentDashSpeed, 0.0f, dashAcceleration * Time.deltaTime);
        }
        else if (isDashing && currentAxisH == 0) // ダッシュ中にキーを離したら減速
        {
            currentDashSpeed = Mathf.MoveTowards(currentDashSpeed, 0.0f, dashAcceleration * Time.deltaTime);
        }

        // ブレーキ処理
        // ダッシュ中に、現在の移動方向と逆のキーが押されたら
        if (isDashing && lastAxisH != 0 && currentAxisH != 0 && Mathf.Sign(lastAxisH) != Mathf.Sign(currentAxisH))
        {
            currentDashSpeed = Mathf.MoveTowards(currentDashSpeed, 0.0f, brakeDeceleration * Time.deltaTime); // 急減速
            if (Mathf.Abs(currentDashSpeed) < 0.1f) // ほぼ完全に止まったら
            {
                currentDashSpeed = 0.0f;
                brakeStunTimer = brakeStunTime; // 硬直タイマー設定
            }
            axisH = 0.0f; // ブレーキ中は入力無効
        }
        else if (brakeStunTimer <= 0) // 硬直中でなければ入力反映
        {
            axisH = currentAxisH;
        }
        else // 硬直中
        {
            axisH = 0.0f;
        }

        // 向きの調整 (硬直中は動かないので、硬直後に入力があったら向く)
        if (axisH > 0.0f && brakeStunTimer <= 0)
        {
            transform.localScale = new Vector2(1, 1);   // 右移動
        }
        else if (axisH < 0.0f && brakeStunTimer <= 0)
        {
            transform.localScale = new Vector2(-1, 1); // 左右反転させる
        }

        // アニメーション更新
        if (onGround)       // 地面の上
        {
            if (axisH == 0)
            {
                nowAnime = stopAnime; // 停止中
            }
            else
            {
                nowAnime = moveAnime; // 移動
            }
        }
        else                // 空中
        {
            nowAnime = jumpAnime;
        }
        if (nowAnime != oldAnime)
        {
            oldAnime = nowAnime;
            animator.Play(nowAnime); // アニメーション再生
        }

        //カメラ制御
        float x;
        float y;
        if (isForceScrollX)    // 横強制スクロール
        {
            x = Camera.main.transform.position.x + (forceScrollSpeedX * Time.deltaTime);
        }
        else
        {
            x = Mathf.Clamp(transform.position.x, camLeft, camRight);
        }
        if (isForceScrollY)    // 縦強制スクロール
        {
            y = Camera.main.transform.position.y + (forceScrollSpeedY * Time.deltaTime);
        }
        else
        {
            y = Mathf.Clamp(transform.position.y, camBottom, camTop);
        }
        Vector3 camPos = new Vector3(x, y, -10);        // カメラ位置のVector3を作る
        Camera.main.transform.position = camPos;        // カメラの更新座標

        // サブスクリーンスクロール
        if (subScreen != null)
        {
            y = subScreen.transform.position.y;
            Vector3 subpos = new Vector3(x / 2.0f, y, subScreen.transform.position.z);
            subScreen.transform.position = subpos;
        }

        lastAxisH = currentAxisH; // 前回の入力を保存
        wasDashing = isDashing;   // 前のフレームのダッシュ状態を保存

    }

    void FixedUpdate()
    {
        if (gameState != GameState.InGame)
        {
            return;
        }

        // ダッシュ中ならcurrentDashSpeedを適用、そうでなければ通常の速度を適用
        float actualMoveSpeed = speed;
        if (isDashing)
        {
            actualMoveSpeed = Mathf.Abs(currentDashSpeed); // currentDashSpeed は方向も含むので絶対値をとる
        }
        else
        {
            // ダッシュ中でない場合は、currentDashSpeedが0に向かって減速していく間はそれを使う
            // そうでない場合は通常のspeed
            actualMoveSpeed = Mathf.Max(speed, Mathf.Abs(currentDashSpeed));
            if (Mathf.Abs(currentDashSpeed) > 0.1f && !isDashing) // ダッシュ解除後の減速中
            {
                actualMoveSpeed = Mathf.Abs(currentDashSpeed);
            }
        }


        if (onGround || axisH != 0)     // 地面の上 or 速度が 0 ではない
        {
            //速度を更新する
            rbody.linearVelocity = new Vector2(axisH * actualMoveSpeed, rbody.linearVelocity.y);
        }
        if (onGround && goJump)         // 地面の上でジャンプキーが押された
        {
            // ジャンプさせる
            Vector2 jumpPw = new Vector2(0, jump);          // ジャンプさせるベクトルを作る
            rbody.AddForce(jumpPw, ForceMode2D.Impulse);    // 瞬間的な力を加える
            goJump = false;                                 // ジャンプフラグを下ろす
        }
    }

    // 接触開始
    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Goal")
        {
            Goal();         // ゴール！！
        }
        else if (collision.gameObject.tag == "Dead")
        {
            GameOver();     // ゲームオーバー
        }
        else if (collision.gameObject.tag == "ScoreItem")
        {
            // スコアアイテム
            ScoreItem item = collision.gameObject.GetComponent<ScoreItem>();  // ScoreItemを得る			
            score = item.itemdata.value;                // スコアを得る
            Destroy(collision.gameObject);              // アイテム削除する
        }
    }
    // ゴール
    public void Goal()
    {
        animator.Play(goalAnime);
        gameState = GameState.GameClear;
        GameStop();             // ゲーム停止
    }
    // ゲームオーバー
    public void GameOver()
    {
        animator.Play(deadAnime);
        gameState = GameState.GameOver;
        GameStop();             // ゲーム停止
        // ゲームオーバー演出
        GetComponent<CapsuleCollider2D>().enabled = false;      // 当たりを消す
        rbody.AddForce(new Vector2(0, 5), ForceMode2D.Impulse); // 上に少し跳ね上げる
    }
    // ゲーム停止
    void GameStop()
    {
        Rigidbody2D rbody = GetComponent<Rigidbody2D>();    // Rigidbody2Dを取ってくる
        rbody.linearVelocity = new Vector2(0, 0);           // 速度を0にして強制停止

        // Playerマップの無効化とUIマップの有効化
        PlayerInput input = GetComponent<PlayerInput>();    // PlayerInput取得
        input.currentActionMap.Disable();                   // Player無効化
        input.SwitchCurrentActionMap("UI");                 // アクションマップをUIに変更
        input.currentActionMap.Enable();                    // UIマップ有効化
    }
}
