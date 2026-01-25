using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AgentController : MonoBehaviour
{
    [Header("Zone References")]
    public Vector2 homeZone;
    public Vector2 officeZone;
    public float zoneRadius = 2f;
    public int homeIndex = -1;

    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float arrivalThreshold = 0.3f;

    [Header("Wandering Settings (変則的な動き)")]
    [Range(0f, 1f)]
    public float detourChance = 0.6f; // 遠回りする確率 (60%)
    public int minWaypoints = 1; // 最小ウェイポイント数
    public int maxWaypoints = 4; // 最大ウェイポイント数
    public float maxDetourDistance = 3f; // 遠回りの最大距離
    public float wanderRadius = 2f; // 寄り道の範囲

    public enum AgentState
    {
        MovingToWork,
        Working,
        MovingHome,
        Resting,
        Shopping
    }
    
    [Header("State Machine")]
    public AgentState currentState = AgentState.Resting;

    [Header("Timing")]
    public float workDuration = 5f;
    public float restDuration = 3f;
    public float shopDuration = 2f;

    [Header("Heatmap Trail (Optional)")]
    public GameObject trailDotPrefab;
    public float trailSpawnInterval = 0.5f;
    private float trailTimer = 0f;

    private Vector2 currentDestination;
    private Vector2 targetPositionInZone;
    private SpriteRenderer spriteRenderer;
    public GameManager gameManager;
    private bool isInShop = false;

    // ウェイポイントシステム
    private List<Vector2> waypoints = new List<Vector2>();
    private int currentWaypointIndex = 0;
    private Vector2 currentTarget;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        // 初期状態: 自宅で休憩中
        currentState = AgentState.Resting;
        StartCoroutine(StateRoutine());
    }

    private void Update()
    {
        // ショップ中は移動しない
        if (isInShop) return;

        // 移動状態の場合のみ移動
        if (currentState == AgentState.MovingToWork || currentState == AgentState.MovingHome)
        {
            MoveToDestination();
            
            // ヒートマップトレイルを生成
            if (trailDotPrefab != null)
            {
                trailTimer += Time.deltaTime;
                if (trailTimer >= trailSpawnInterval)
                {
                    SpawnTrailDot();
                    trailTimer = 0f;
                }
            }
        }
    }

    private void MoveToDestination()
    {
        Vector2 currentPosition = transform.position;
        
        // 現在のターゲット（ウェイポイントまたは最終目的地）に向かって移動
        Vector2 newPosition = Vector2.MoveTowards(currentPosition, currentTarget, moveSpeed * Time.deltaTime);
        transform.position = newPosition;

        // 現在のターゲットに到着したかチェック
        if (Vector2.Distance(newPosition, currentTarget) < arrivalThreshold)
        {
            // 次のウェイポイントへ
            currentWaypointIndex++;
            
            if (currentWaypointIndex < waypoints.Count)
            {
                // まだウェイポイントがある場合
                currentTarget = waypoints[currentWaypointIndex];
            }
            else
            {
                // 全てのウェイポイントを通過し、最終目的地に到着
            OnArrived();
            }
        }
    }

    private void OnArrived()
    {
        // 目的地に到着した時の処理
        if (currentState == AgentState.MovingToWork)
        {
            currentState = AgentState.Working;
        }
        else if (currentState == AgentState.MovingHome)
        {
            currentState = AgentState.Resting;
        }
    }

    private IEnumerator StateRoutine()
    {
        // 最初だけすぐに動き出す
        bool isFirstMove = true;
        
        while (true)
        {
            switch (currentState)
            {
                case AgentState.Resting:
                    // 休憩中（最初の休憩はスキップ）
                    if (isFirstMove)
                    {
                        isFirstMove = false;
                        yield return new WaitForSeconds(Random.Range(0f, 0.5f)); // ランダムな短い遅延
                    }
                    else
                    {
                        yield return new WaitForSeconds(restDuration);
                    }
                    // 仕事に向かう
                    StartMovingToWork();
                    break;

                case AgentState.Working:
                    // 仕事中
                    yield return new WaitForSeconds(workDuration);
                    // 家に帰る
                    StartMovingHome();
                    break;

                case AgentState.Shopping:
                    // ショップ中は待機
                    yield return null;
                    break;

                default:
                    // 移動中は待機
                    yield return null;
                    break;
            }
        }
    }

    private void StartMovingToWork()
    {
        currentState = AgentState.MovingToWork;
        Vector2 startPos = transform.position;
        targetPositionInZone = officeZone + Random.insideUnitCircle * zoneRadius * 0.5f;
        
        // ウェイポイントを生成
        GenerateWaypoints(startPos, targetPositionInZone);
    }

    private void StartMovingHome()
    {
        currentState = AgentState.MovingHome;
        Vector2 startPos = transform.position;
        targetPositionInZone = homeZone + Random.insideUnitCircle * zoneRadius * 0.5f;
        
        // ウェイポイントを生成
        GenerateWaypoints(startPos, targetPositionInZone);
    }

    /// <summary>
    /// 出発地から目的地までのウェイポイントを生成
    /// </summary>
    private void GenerateWaypoints(Vector2 start, Vector2 destination)
    {
        waypoints.Clear();
        currentWaypointIndex = 0;
        
        // 遠回りするかどうかをランダムに決定
        bool shouldDetour = Random.value < detourChance;
        
        if (shouldDetour)
        {
            // ランダムな数のウェイポイントを生成
            int waypointCount = Random.Range(minWaypoints, maxWaypoints + 1);
            
            Vector2 currentPos = start;
            
            for (int i = 0; i < waypointCount; i++)
            {
                // 進捗率 (0から1)
                float progress = (float)(i + 1) / (waypointCount + 1);
                
                // 直線上の中間点
                Vector2 linearPoint = Vector2.Lerp(start, destination, progress);
                
                // ランダムなオフセットを追加（寄り道）
                Vector2 perpendicular = GetPerpendicular(destination - start).normalized;
                float detourAmount = Random.Range(-maxDetourDistance, maxDetourDistance);
                
                // 追加のランダム要素
                Vector2 randomOffset = Random.insideUnitCircle * wanderRadius;
                
                Vector2 waypoint = linearPoint + perpendicular * detourAmount + randomOffset;
                
                // 画面内に収める
                waypoint = ClampToScreenBounds(waypoint);
                
                waypoints.Add(waypoint);
            }
        }
        
        // 最終目的地を追加
        waypoints.Add(destination);
        
        // 最初のターゲットを設定
        currentTarget = waypoints[0];
    }

    /// <summary>
    /// ベクトルに垂直なベクトルを取得
    /// </summary>
    private Vector2 GetPerpendicular(Vector2 v)
    {
        return new Vector2(-v.y, v.x);
    }

    /// <summary>
    /// 位置を画面内に収める
    /// </summary>
    private Vector2 ClampToScreenBounds(Vector2 position)
    {
        if (Camera.main != null)
        {
            float cameraHeight = Camera.main.orthographicSize;
            float cameraWidth = cameraHeight * Camera.main.aspect;
            
            // 少し余裕を持たせる
            float margin = 0.5f;
            position.x = Mathf.Clamp(position.x, -cameraWidth + margin, cameraWidth - margin);
            position.y = Mathf.Clamp(position.y, -cameraHeight + margin, cameraHeight - margin);
        }
        return position;
    }

    private Vector2 GetRandomPositionInZone(Vector2 zoneCenter)
    {
        Vector2 randomOffset = Random.insideUnitCircle * zoneRadius;
        return zoneCenter + randomOffset;
    }

    private void SpawnTrailDot()
    {
        GameObject dot = Instantiate(trailDotPrefab, transform.position, Quaternion.identity);
        // トレイルドットは時間経過で消える
        Destroy(dot, 5f);
    }
    

    // ショップのトリガーに入った時
    public void OnShopTriggerEnter(ShopController shop)
    {
        // ショップ中または休憩/仕事中は訪問しない
        if (isInShop || currentState == AgentState.Working || currentState == AgentState.Resting)
            return;

        // 基本確率は50%
        float baseChance = 0.5f;
        
        // 近くの競合店の数を取得
        int nearbyCompetitors = shop.GetNearbyCompetitorCount();
        
        // 競合店が1つ増えるごとに確率が5%減少（最低5%まで）
        float penaltyPerCompetitor = 0.05f;
        float finalChance = Mathf.Max(0.05f, baseChance - (nearbyCompetitors * penaltyPerCompetitor));
        
        // 計算された確率でショップに立ち寄る
        if (Random.value < finalChance)
        {
            StartCoroutine(VisitShop(shop));
        }
    }
    
    // ライバル店のトリガーに入った時
    public void OnRivalShopTriggerEnter(RivalShopController rivalShop)
    {
        // ショップ中または休憩/仕事中は訪問しない
        if (isInShop || currentState == AgentState.Working || currentState == AgentState.Resting)
            return;

        // 基本確率（40%）
        float baseChance = rivalShop.attractionChance / 100f;
        
        // 近くの競合店の数を取得
        int nearbyCompetitors = rivalShop.GetNearbyCompetitorCount();
        
        // 競合店が1つ増えるごとに確率が5%減少（最低5%まで）
        float penaltyPerCompetitor = 0.05f;
        float finalChance = Mathf.Max(0.05f, baseChance - (nearbyCompetitors * penaltyPerCompetitor));
        
        // 計算された確率でライバル店に立ち寄る
        if (Random.value < finalChance)
        {
            StartCoroutine(VisitRivalShop(rivalShop));
        }
    }

    private IEnumerator VisitShop(ShopController shop)
    {
        isInShop = true;
        AgentState previousState = currentState;
        currentState = AgentState.Shopping;

        // スプライトを一時的に非表示
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        // 売上を追加
        shop.OnCustomerVisit();

        // ショップに滞在
        yield return new WaitForSeconds(shopDuration);

        // スプライトを再表示
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }

        // 元の状態に戻る
        currentState = previousState;
        isInShop = false;
    }
    
    private IEnumerator VisitRivalShop(RivalShopController rivalShop)
    {
        isInShop = true;
        AgentState previousState = currentState;
        currentState = AgentState.Shopping;

        // スプライトの色を変えて識別
        Color originalColor = Color.white;
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            spriteRenderer.color = Color.red; // ライバル店利用中は赤
        }

        // ライバル店で買い物
        rivalShop.OnCustomerVisit();

        // ショップに滞在
        yield return new WaitForSeconds(shopDuration);

        // 元の色に戻す
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }

        // 元の状態に戻る
        currentState = previousState;
        isInShop = false;
    }
}
