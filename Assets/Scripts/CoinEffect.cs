using UnityEngine;

public class CoinEffect : MonoBehaviour
{
    [Header("Animation Settings")]
    public float floatHeight = 1.5f; // 浮き上がる高さ
    public float floatDuration = 1.0f; // アニメーション時間
    public float fadeDuration = 0.5f; // フェードアウト時間
    
    private Vector3 startPosition;
    private float elapsedTime = 0f;
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        startPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }
        
        // 最前面に表示
        spriteRenderer.sortingOrder = 100;
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        
        // 浮き上がるアニメーション
        float progress = elapsedTime / floatDuration;
        
        if (progress <= 1f)
        {
            // イージングアウト（減速）
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
            
            // Y座標を上に移動
            Vector3 newPosition = startPosition + Vector3.up * (floatHeight * easedProgress);
            transform.position = newPosition;
            
            // フェードアウト開始タイミング
            if (progress > (1f - fadeDuration / floatDuration))
            {
                float fadeProgress = (progress - (1f - fadeDuration / floatDuration)) / (fadeDuration / floatDuration);
                Color color = spriteRenderer.color;
                color.a = 1f - fadeProgress;
                spriteRenderer.color = color;
            }
        }
        else
        {
            // アニメーション終了後、オブジェクトを破棄
            Destroy(gameObject);
        }
    }
}
