using UnityEngine;

public class RivalShopController : MonoBehaviour
{
    [Header("Rival Shop Settings")]
    public int attractionChance = 40; // プレイヤーより高い確率（基本値）
    public float influenceRadius = 2f;
    public float competitionCheckRadius = 2f; // 競合店をチェックする範囲（3f→2fに変更）
    
    [HideInInspector]
    public GameManager gameManager;

    private CircleCollider2D triggerCollider;
    private int customersServed = 0;

    private void Start()
    {
        // CircleCollider2Dを追加
        triggerCollider = gameObject.GetComponent<CircleCollider2D>();
        if (triggerCollider == null)
        {
            triggerCollider = gameObject.AddComponent<CircleCollider2D>();
        }
        
        triggerCollider.isTrigger = true;
        triggerCollider.radius = influenceRadius;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        AgentController agent = other.GetComponent<AgentController>();
        if (agent != null)
        {
            agent.OnRivalShopTriggerEnter(this);
        }
    }

    public void OnCustomerVisit()
    {
        customersServed++;
        Debug.Log("Rival Shop served customer! Total: " + customersServed);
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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, influenceRadius);
    }
}





