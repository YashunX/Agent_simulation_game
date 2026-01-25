using UnityEngine;
using TMPro;

public class ShopController : MonoBehaviour
{
    [Header("Shop Settings")]
    public int[] possibleSales = new int[] { 10, 20 }; // ランダムな売上額（10か20）
    public float influenceRadius = 1.5f;
    public float competitionCheckRadius = 2f; // 競合店をチェックする範囲（3f→2fに変更）

    [Header("References")]
    public GameManager gameManager;
    
    [Header("UI")]
    public GameObject probabilityTextPrefab; // 確率表示用テキストのプレハブ
    private TextMeshPro probabilityText; // 確率表示用テキスト
    private float updateInterval = 0.5f; // 更新間隔（秒）
    private float updateTimer = 0f;
    
    [Header("Coin Effect")]
    public Sprite coinSprite; // coin.png
    public float coinSpawnHeight = 0.5f; // コインの出現高さ
    public float coinSize = 0.3f; // コインのサイズ（0.1〜1.0推奨）

    private CircleCollider2D triggerCollider;

    private void Start()
    {
        // CircleCollider2Dを追加（トリガーとして設定）
        triggerCollider = gameObject.GetComponent<CircleCollider2D>();
        if (triggerCollider == null)
        {
            triggerCollider = gameObject.AddComponent<CircleCollider2D>();
        }
        
        triggerCollider.isTrigger = true;
        triggerCollider.radius = influenceRadius;
        
        // 確率表示テキストを作成
        CreateProbabilityText();
    }
    
    private void Update()
    {
        // 定期的に確率を更新
        updateTimer += Time.deltaTime;
        if (updateTimer >= updateInterval)
        {
            UpdateProbabilityDisplay();
            updateTimer = 0f;
        }
    }
    
    private void CreateProbabilityText()
    {
        // テキストオブジェクトを作成
        GameObject textObj = new GameObject("ProbabilityText");
        textObj.transform.SetParent(transform);
        textObj.transform.localPosition = new Vector3(0, 0.8f, 0); // ショップの上に配置
        
        // TextMeshProコンポーネントを追加
        probabilityText = textObj.AddComponent<TextMeshPro>();
        probabilityText.fontSize = 3;
        probabilityText.alignment = TextAlignmentOptions.Center;
        probabilityText.color = Color.white;
        probabilityText.sortingOrder = 10; // 最前面に表示
        
        // 初期表示
        UpdateProbabilityDisplay();
    }
    
    private void UpdateProbabilityDisplay()
    {
        if (probabilityText == null) return;
        
        // 基本確率（AgentControllerと同じ値）
        float baseChance = 0.5f;
        
        // 近くの競合店の数を取得
        int nearbyCompetitors = GetNearbyCompetitorCount();
        
        // 競合店が1つ増えるごとに確率が5%減少（最低5%まで）
        float penaltyPerCompetitor = 0.05f;
        float finalChance = Mathf.Max(0.05f, baseChance - (nearbyCompetitors * penaltyPerCompetitor));
        
        // パーセント表示
        int percentage = Mathf.RoundToInt(finalChance * 100);
        probabilityText.text = percentage + "%";
        
        // 確率に応じて色を変える
        if (percentage >= 40)
        {
            probabilityText.color = Color.green;
        }
        else if (percentage >= 25)
        {
            probabilityText.color = Color.yellow;
        }
        else
        {
            probabilityText.color = Color.red;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // エージェントがトリガーに入った時
        AgentController agent = other.GetComponent<AgentController>();
        if (agent != null)
        {
            agent.OnShopTriggerEnter(this);
        }
    }

    public void OnCustomerVisit()
    {
        // 顧客が訪問した時、ランダムな売上を追加
        if (gameManager != null)
        {
            int randomSale = possibleSales[Random.Range(0, possibleSales.Length)];
            gameManager.AddSale(randomSale);
            
            // コインエフェクトを表示
            SpawnCoinEffect();
        }
    }
    
    private void SpawnCoinEffect()
    {
        if (coinSprite == null) return;
        
        // コインオブジェクトを作成
        GameObject coinObj = new GameObject("CoinEffect");
        coinObj.transform.position = transform.position + Vector3.up * coinSpawnHeight;
        
        // SpriteRendererを追加
        SpriteRenderer sr = coinObj.AddComponent<SpriteRenderer>();
        sr.sprite = coinSprite;
        sr.sortingOrder = 100; // 最前面に表示
        
        // スケールを調整（Inspectorで設定可能）
        coinObj.transform.localScale = Vector3.one * coinSize;
        
        // CoinEffectスクリプトを追加
        CoinEffect coinEffect = coinObj.AddComponent<CoinEffect>();
        coinEffect.floatHeight = 1.5f;
        coinEffect.floatDuration = 1.0f;
        coinEffect.fadeDuration = 0.5f;
    }
    
    /// <summary>
    /// 近くの競合店の数を取得
    /// </summary>
    public int GetNearbyCompetitorCount()
    {
        int count = 0;
        
        // 近くの全てのコライダーを取得
        Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(transform.position, competitionCheckRadius);
        
        foreach (Collider2D col in nearbyColliders)
        {
            // 自分自身は除外
            if (col.gameObject == gameObject) continue;
            
            // ShopControllerまたはRivalShopControllerがあればカウント
            if (col.GetComponent<ShopController>() != null || col.GetComponent<RivalShopController>() != null)
            {
                count++;
            }
        }
        
        return count;
    }

    // ギズモで影響範囲を表示（エディタ上で確認用）
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, influenceRadius);
    }
}


