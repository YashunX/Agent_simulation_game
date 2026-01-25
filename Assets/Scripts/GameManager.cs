using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Agent Settings")]
    public GameObject agentPrefab;
    public int numberOfAgents = 10;
    public int numberOfHomes = 10;

    [Header("Zone Settings")]
    public Vector2 officeZoneCenter = new Vector2(0f, 0f); // 中央固定
    public float officeZoneRadius = 2f;
    public float homeSpawnRadius = 8f; // オフィスからの距離
    public float homeZoneRadius = 1f;
    
    private List<Vector2> homePositions = new List<Vector2>();

    [Header("Shop Settings")]
    public GameObject shopPrefab;
    public int initialShopCount = 0;
    public int maxShops = 10;
    public int shopCost = 50;
    public float minDistanceFromOffice = 0.5f; // オフィスからの最小距離
    public bool showRestrictedZone = true; // 禁止区域を表示するか
    private int currentShopCount = 0;
    private List<GameObject> shops = new List<GameObject>();
    private GameObject restrictedZoneVisual;
    
    [Header("Economy")]
    public int initialMoney = 150; // 初期資金
    
    [Header("Home Display")]
    public GameObject homePrefab; // 家の視覚表示用
    
    [Header("Office Display")]
    public GameObject officePrefab; // オフィスの視覚表示用
    
    [Header("Cursor")]
    public GameObject cursorPrefab;
    private GameObject cursorInstance;

    [Header("UI References")]
    public TextMeshProUGUI salesText;
    public TextMeshProUGUI shopInfoText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI resultText; // クリア/ゲームオーバー表示用
    public GameObject timerPanel; // タイマー用パネル（TimerTextの親）
    private int totalSales = 0;
    
    [Header("Game Timer")]
    public float gameDuration = 90f; // 1分半 = 90秒
    private float remainingTime;
    private bool isGameOver = false;
    private bool isGameStarted = false; // ゲームが開始されたか
    
    [Header("Clear Conditions")]
    public int clearMoney = 500; // クリアに必要な所持金（300→500に変更）
    public int clearShopCount = 6; // クリアに必要な店舗数（5→6に変更）
    
    [Header("Screen Images")]
    public UnityEngine.UI.Image startScreenImage; // 説明画面
    public Sprite startScreenSprite1; // 説明画面1ページ目
    public Sprite startScreenSprite2; // 説明画面2ページ目
    public Sprite winScreenSprite; // win.png
    public Sprite loseScreenSprite; // lose.png
    
    private int currentTutorialPage = 1; // 現在の説明ページ（1または2）
    
    [Header("Score Rank Images")]
    public UnityEngine.UI.Image scoreRankImage; // スコアランク表示用
    public Sprite rankS;
    public Sprite rankAplus;
    public Sprite rankA;
    public Sprite rankBplus;
    public Sprite rankB;
    public Sprite rankCplus;
    public Sprite rankC;
    public Sprite rankF;
    
    [Header("Rival Shops")]
    public GameObject rivalShopPrefab;
    public int numberOfRivalShops = 2;
    private List<GameObject> rivalShops = new List<GameObject>();

    [Header("Agents List")]
    public List<GameObject> agents = new List<GameObject>();

    private void Start()
    {
        // 初期資金を設定
        totalSales = initialMoney;
        
        // タイマーを初期化
        remainingTime = gameDuration;
        isGameOver = false;
        isGameStarted = false;
        
        // 結果テキストを非表示にする
        if (resultText != null)
        {
            resultText.gameObject.SetActive(false);
            resultText.text = ""; // テキストもクリア
            resultText.fontSize = 48; // フォントサイズを大きく
        }
        
        // スコアランク画像を非表示にする
        if (scoreRankImage != null)
        {
            scoreRankImage.gameObject.SetActive(false);
        }
        
        // タイマーパネルを非表示にする
        if (timerPanel != null)
        {
            timerPanel.SetActive(false);
        }
        
        // 説明画面を表示
        ShowStartScreen();
        
        // オフィスを配置
        SpawnOffice();
        
        // 家の位置をランダム生成
        GenerateHomePositions();
        
        // 家の視覚化を配置
        SpawnHomes();
        
        // カーソルを生成
        if (cursorPrefab != null)
        {
            cursorInstance = Instantiate(cursorPrefab);
        }

        // 初期ショップを配置
        if (initialShopCount > 0)
        {
            SpawnInitialShops();
        }
        
        // ライバル店を配置
        SpawnRivalShops();

        // エージェントを生成（最初は停止状態）
        SpawnAgents();
        StopAllAgents();
        
        // 禁止区域を可視化
        if (showRestrictedZone)
        {
            CreateRestrictedZoneVisual();
        }

        // UI更新
        UpdateUI();
    }

    private void Update()
    {
        // 説明画面でスペースキーを押したとき
        if (!isGameStarted && !isGameOver && Input.GetKeyDown(KeyCode.Space))
        {
            if (currentTutorialPage == 1)
            {
                // 1ページ目 → 2ページ目へ
                ShowTutorialPage2();
            }
            else if (currentTutorialPage == 2)
            {
                // 2ページ目 → ゲーム開始
                StartGame();
            }
        }
        
        // ゲームオーバー後、スペースキーでリセット
        if (isGameOver && Input.GetKeyDown(KeyCode.Space))
        {
            ResetGame();
        }
        
        // ゲーム開始後のみ処理
        if (!isGameStarted) return;
        
        // ゲームオーバーでない場合のみタイマーを更新
        if (!isGameOver)
        {
            remainingTime -= Time.deltaTime;
            
            // 残り10秒で警告音を1回だけ鳴らす
            if (remainingTime <= 10f && remainingTime > 9.9f)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayWarningSound();
                }
            }
            
            if (remainingTime <= 0)
            {
                remainingTime = 0;
                CheckGameResult();
            }
            
            UpdateTimerUI();
        }
        
        // カーソルをマウス位置に追従
        if (cursorInstance != null)
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0;
            cursorInstance.transform.position = mousePos;
        }

        // ゲームオーバーでない場合のみショップを配置可能
        if (!isGameOver && Input.GetMouseButtonDown(0))
        {
            PlaceShop();
        }
    }

    private void SpawnAgents()
    {
        for (int i = 0; i < numberOfAgents; i++)
        {
            // 各エージェントに家を割り当て（家の数より少ない場合は家を共有）
            int homeIndex = i % numberOfHomes;
            Vector2 homePos = homePositions[homeIndex];
            Vector2 spawnPosition = homePos + Random.insideUnitCircle * homeZoneRadius;

            GameObject agent = Instantiate(agentPrefab, spawnPosition, Quaternion.identity);
            agent.name = "Agent_" + i;

            // AgentControllerに情報を設定
            AgentController controller = agent.GetComponent<AgentController>();
            if (controller != null)
            {
                controller.homeZone = homePos;
                controller.officeZone = officeZoneCenter;
                controller.zoneRadius = homeZoneRadius;
                controller.gameManager = this;
                controller.homeIndex = homeIndex;
            }

            agents.Add(agent);
        }
    }

    private void PlaceShop()
    {
        if (shopPrefab == null) return;
        
        // 軒数制限チェック
        if (currentShopCount >= maxShops)
        {
            Debug.Log("最大軒数に達しています！");
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayErrorSound();
            }
            return;
        }
        
        // コストチェック
        if (totalSales < shopCost)
        {
            Debug.Log("売上が足りません！必要: $" + shopCost + " 現在: $" + totalSales);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayErrorSound();
            }
            return;
        }

        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        
        // オフィスからの距離チェック
        float distanceFromOffice = Vector2.Distance(mousePos, officeZoneCenter);
        if (distanceFromOffice < minDistanceFromOffice)
        {
            Debug.Log("オフィスの近くには建てられません！");
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayErrorSound();
            }
            return;
        }

        GameObject shop = Instantiate(shopPrefab, mousePos, Quaternion.identity);
        shop.name = "Shop_" + currentShopCount;
        
        // ShopControllerを設定
        ShopController shopController = shop.GetComponent<ShopController>();
        if (shopController != null)
        {
            shopController.gameManager = this;
        }
        
        shops.Add(shop);
        currentShopCount++;
        
        // コストを消費
        totalSales -= shopCost;
        
        // 建設音を再生
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayShopBuildSound();
        }
        
        // UI更新
        UpdateUI();
    }

    private void GenerateHomePositions()
    {
        homePositions.Clear();
        
        for (int i = 0; i < numberOfHomes; i++)
        {
            float angle = (360f / numberOfHomes) * i + Random.Range(-15f, 15f);
            float distance = homeSpawnRadius + Random.Range(-1f, 1f);
            
            Vector2 position = officeZoneCenter + new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad) * distance,
                Mathf.Sin(angle * Mathf.Deg2Rad) * distance
            );
            
            homePositions.Add(position);
        }
        
        Debug.Log("Generated " + homePositions.Count + " homes around office at " + officeZoneCenter);
    }
    
    private void SpawnOffice()
    {
        if (officePrefab == null) return;
        
        GameObject office = Instantiate(officePrefab, officeZoneCenter, Quaternion.identity);
        office.name = "Office";
        
        // オフィスのOrder in Layerを設定（背景より前、エージェントより後ろ）
        SpriteRenderer sr = office.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = -1;
        }
    }
    
    private void SpawnHomes()
    {
        if (homePrefab == null) return;
        
        for (int i = 0; i < homePositions.Count; i++)
        {
            GameObject home = Instantiate(homePrefab, homePositions[i], Quaternion.identity);
            home.name = "Home_" + i;
        }
    }
    
    private void SpawnRivalShops()
    {
        if (rivalShopPrefab == null) return;
        
        float minDistanceBetweenRivalShops = 2.5f; // ライバル店同士の最小距離
        
        for (int i = 0; i < numberOfRivalShops; i++)
        {
            Vector2 randomPos;
            int attempts = 0;
            int maxAttempts = 100;
            bool validPosition = false;
            
            do
            {
                // オフィスの近く（禁止区域の外側）にランダム配置
                // 禁止区域の外側から少し離れた範囲（minDistanceFromOffice + 0.5 ～ 4.0）
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float distance = Random.Range(minDistanceFromOffice + 0.5f, 4f);
                
                randomPos = officeZoneCenter + new Vector2(
                    Mathf.Cos(angle) * distance,
                    Mathf.Sin(angle) * distance
                );
                
                // オフィスからの距離チェック
                if (Vector2.Distance(randomPos, officeZoneCenter) < minDistanceFromOffice)
                {
                    attempts++;
                    continue;
                }
                
                // 既存のライバル店からの距離チェック
                validPosition = true;
                foreach (GameObject existingRivalShop in rivalShops)
                {
                    if (Vector2.Distance(randomPos, existingRivalShop.transform.position) < minDistanceBetweenRivalShops)
                    {
                        validPosition = false;
                        break;
                    }
                }
                
                attempts++;
            }
            while (!validPosition && attempts < maxAttempts);
            
            GameObject rivalShop = Instantiate(rivalShopPrefab, randomPos, Quaternion.identity);
            rivalShop.name = "RivalShop_" + i;
            
            // RivalShopControllerを設定
            RivalShopController rivalController = rivalShop.GetComponent<RivalShopController>();
            if (rivalController != null)
            {
                rivalController.gameManager = this;
            }
            
            rivalShops.Add(rivalShop);
        }
    }
    
    private void SpawnInitialShops()
    {
        if (shopPrefab == null) return;
        
        for (int i = 0; i < initialShopCount; i++)
        {
            // ランダムな家とオフィスの間の位置にショップを配置
            Vector2 randomHome = homePositions[Random.Range(0, homePositions.Count)];
            Vector2 randomPos = Vector2.Lerp(randomHome, officeZoneCenter, Random.Range(0.3f, 0.7f));
            randomPos += Random.insideUnitCircle * 2f;
            
            GameObject shop = Instantiate(shopPrefab, randomPos, Quaternion.identity);
            shop.name = "InitialShop_" + i;
            
            ShopController shopController = shop.GetComponent<ShopController>();
            if (shopController != null)
            {
                shopController.gameManager = this;
            }
            
            shops.Add(shop);
            currentShopCount++;
        }
    }

    public void AddSale(int amount)
    {
        totalSales += amount;
        
        // お金が入る音を再生
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMoneySound();
        }
        
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (salesText != null)
        {
            salesText.text = "所持金: " + totalSales.ToString();
        }
        
        if (shopInfoText != null)
        {
            shopInfoText.text = "店舗数: " + currentShopCount + "/" + maxShops + " | 建設費: " + shopCost;
        }
    }
    
    
    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(remainingTime / 60);
            int seconds = Mathf.FloorToInt(remainingTime % 60);
            timerText.text = string.Format("残り時間: {0:0}:{1:00}", minutes, seconds);
            
            // 残り時間が少なくなったら色を変える
            if (remainingTime <= 10f)
            {
                timerText.color = Color.red;
            }
            else if (remainingTime <= 30f)
            {
                timerText.color = Color.yellow;
            }
            else
            {
                timerText.color = Color.white;
            }
        }
    }
    
    private void CheckGameResult()
    {
        isGameOver = true;
        
        // エージェントの動きを止める
        StopAllAgents();
        
        // BGMを停止
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
        }
        
        // クリア条件をチェック
        bool isCleared = (totalSales >= clearMoney && currentShopCount >= clearShopCount);
        
        // タイマーテキストを更新
        if (timerText != null)
        {
            timerText.text = "ゲーム終了！";
            timerText.color = Color.red;
        }
        
        // 結果画面を表示
        ShowResultScreen(isCleared);
        
        // 結果を表示
        if (resultText != null)
        {
            if (isCleared)
            {
                resultText.text = "ゲームクリア！\n所持金: " + totalSales + " / 店舗数: " + currentShopCount;
                resultText.color = Color.green;
                
                // クリア音を再生
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayClearSound();
                }
                
                Debug.Log("ゲームクリア！所持金: " + totalSales + " / 店舗数: " + currentShopCount);
            }
            else
            {
                resultText.text = "ゲームオーバー\n所持金: " + totalSales + " / 店舗数: " + currentShopCount + " (クリア条件: 所持金" + clearMoney + "以上 & 店舗数" + clearShopCount + "以上)";
                resultText.color = Color.red;
                
                // ゲームオーバー音を再生
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayGameOverSound();
                }
                
                Debug.Log("ゲームオーバー。所持金: " + totalSales + " / 店舗数: " + currentShopCount);
            }
            resultText.gameObject.SetActive(true);
        }
    }

    private void CreateRestrictedZoneVisual()
    {
        // 禁止区域を表示する円を作成（点線）
        restrictedZoneVisual = new GameObject("RestrictedZone");
        restrictedZoneVisual.transform.position = officeZoneCenter;
        
        // 濃いめの赤色
        Color restrictedColor = new Color(1f, 0.3f, 0.3f, 0.7f);
        
        // 点線を作るために複数の短い線分を描画
        int totalDashes = 24; // 点線の数
        float dashAngle = 360f / totalDashes; // 各点線の角度
        float dashLengthAngle = dashAngle * 0.6f; // 実線部分の角度（60%）
        
        for (int i = 0; i < totalDashes; i++)
        {
            GameObject dashObj = new GameObject("Dash_" + i);
            dashObj.transform.SetParent(restrictedZoneVisual.transform);
            dashObj.transform.localPosition = Vector3.zero;
            
            LineRenderer lr = dashObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.startWidth = 0.12f;
            lr.endWidth = 0.12f;
            lr.startColor = restrictedColor;
            lr.endColor = restrictedColor;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.sortingOrder = 1;
            
            // 点線の開始角度と終了角度
            float startAngle = (dashAngle * i) * Mathf.Deg2Rad;
            float endAngle = (dashAngle * i + dashLengthAngle) * Mathf.Deg2Rad;
            
            // 点線の開始位置と終了位置
            Vector3 startPos = new Vector3(
                Mathf.Cos(startAngle) * minDistanceFromOffice,
                Mathf.Sin(startAngle) * minDistanceFromOffice,
                0
            );
            Vector3 endPos = new Vector3(
                Mathf.Cos(endAngle) * minDistanceFromOffice,
                Mathf.Sin(endAngle) * minDistanceFromOffice,
                0
            );
            
            // LineRendererに位置を設定
            lr.positionCount = 2;
            lr.SetPosition(0, startPos);
            lr.SetPosition(1, endPos);
        }
    }

    // ゾーン内のランダムな位置を取得
    public Vector2 GetRandomPositionInZone(Vector2 zoneCenter, float radius)
    {
        Vector2 randomOffset = Random.insideUnitCircle * radius;
        return zoneCenter + randomOffset;
    }
    
    private void ShowStartScreen()
    {
        currentTutorialPage = 1; // 1ページ目から開始
        
        if (startScreenImage != null && startScreenSprite1 != null)
        {
            startScreenImage.sprite = startScreenSprite1;
            startScreenImage.gameObject.SetActive(true);
        }
    }
    
    private void ShowTutorialPage2()
    {
        currentTutorialPage = 2;
        
        if (startScreenImage != null && startScreenSprite2 != null)
        {
            startScreenImage.sprite = startScreenSprite2;
        }
    }
    
    private void StartGame()
    {
        isGameStarted = true;
        currentTutorialPage = 1; // リセット
        
        // 説明画面を非表示
        if (startScreenImage != null)
        {
            startScreenImage.gameObject.SetActive(false);
        }
        
        // タイマーパネルを表示
        if (timerPanel != null)
        {
            timerPanel.SetActive(true);
        }
        
        // BGMを開始
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBGM();
        }
        
        // エージェントを動かす
        ResumeAllAgents();
    }
    
    private void ShowResultScreen(bool isCleared)
    {
        if (startScreenImage != null)
        {
            if (isCleared && winScreenSprite != null)
            {
                startScreenImage.sprite = winScreenSprite;
            }
            else if (!isCleared && loseScreenSprite != null)
            {
                startScreenImage.sprite = loseScreenSprite;
            }
            startScreenImage.gameObject.SetActive(true);
        }
        
        // スコアランクを表示
        ShowScoreRank(isCleared);
    }
    
    private void ShowScoreRank(bool isCleared)
    {
        if (scoreRankImage == null) return;
        
        Sprite rankSprite = GetScoreRankSprite(isCleared);
        if (rankSprite != null)
        {
            scoreRankImage.sprite = rankSprite;
            
            // Canvasの最前面に配置
            scoreRankImage.transform.SetAsLastSibling();
            
            // CanvasのSorting Orderを確認（デバッグ用）
            Canvas canvas = scoreRankImage.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                Debug.Log("ScoreRankImage displayed. Canvas Sort Order: " + canvas.sortingOrder);
            }
            
            scoreRankImage.gameObject.SetActive(true);
            Debug.Log("ScoreRank displayed: " + rankSprite.name);
        }
        else
        {
            Debug.LogWarning("ScoreRank sprite is null!");
        }
    }
    
    private Sprite GetScoreRankSprite(bool isCleared)
    {
        // ゲームオーバーの場合はFランク
        if (!isCleared)
        {
            return rankF;
        }
        
        // Sランク: 店舗数10 かつ 所持金650以上
        if (currentShopCount >= 10 && totalSales >= 650)
        {
            return rankS;
        }
        
        // A+ランク: 店舗数9以上 かつ 所持金600以上
        if (currentShopCount >= 9 && totalSales >= 600)
        {
            return rankAplus;
        }
        
        // Aランク: 店舗数8以上 かつ 所持金580以上
        if (currentShopCount >= 8 && totalSales >= 580)
        {
            return rankA;
        }
        
        // B+ランク: 店舗数7以上 かつ 所持金550以上
        if (currentShopCount >= 7 && totalSales >= 550)
        {
            return rankBplus;
        }
        
        // Bランク: 店舗数7以上 または 所持金530以上
        if (currentShopCount >= 7 || totalSales >= 530)
        {
            return rankB;
        }
        
        // C+ランク: 店舗数6以上 かつ 所持金510以上
        if (currentShopCount >= 6 && totalSales >= 510)
        {
            return rankCplus;
        }
        
        // Cランク: クリア条件達成の最低ライン
        return rankC;
    }
    
    private void StopAllAgents()
    {
        foreach (GameObject agent in agents)
        {
            AgentController controller = agent.GetComponent<AgentController>();
            if (controller != null)
            {
                controller.enabled = false;
            }
        }
    }
    
    private void ResumeAllAgents()
    {
        foreach (GameObject agent in agents)
        {
            AgentController controller = agent.GetComponent<AgentController>();
            if (controller != null)
            {
                controller.enabled = true;
            }
        }
    }
    
    private void ResetGame()
    {
        // シーンをリロード
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
        );
    }
}


