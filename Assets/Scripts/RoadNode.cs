using System.Collections.Generic;
using UnityEngine;

public class RoadNode : MonoBehaviour
{
    public List<RoadNode> connectedNodes = new List<RoadNode>();
    public bool isHome = false;
    public bool isOffice = false;
    public int homeIndex = -1; // どの家に対応するか
    
    private SpriteRenderer spriteRenderer;
    private List<LineRenderer> lineRenderers = new List<LineRenderer>();
    
    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }
    
    public void SetNodeType(NodeType type)
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
            
        switch (type)
        {
            case NodeType.Home:
                isHome = true;
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(0, 1, 0, 0.5f); // 半透明の緑
                break;
            case NodeType.Office:
                isOffice = true;
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(0, 0, 1, 0.5f); // 半透明の青
                break;
            case NodeType.Road:
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(0.5f, 0.5f, 0.5f, 0.8f); // グレー
                break;
        }
    }
    
    public RoadNode GetRandomConnectedNode()
    {
        if (connectedNodes.Count == 0) return null;
        return connectedNodes[Random.Range(0, connectedNodes.Count)];
    }
    
    public void DrawConnectionLines()
    {
        // 既存の線を削除
        foreach (LineRenderer lr in lineRenderers)
        {
            if (lr != null) Destroy(lr.gameObject);
        }
        lineRenderers.Clear();
        
        // 各接続ノードへの線を描画
        foreach (RoadNode node in connectedNodes)
        {
            if (node == null) continue;
            
            // 重複を避けるため、自分のIDが相手より小さい場合のみ描画
            if (GetInstanceID() < node.GetInstanceID())
            {
                GameObject lineObj = new GameObject("RoadLine");
                lineObj.transform.SetParent(transform);
                
                LineRenderer lr = lineObj.AddComponent<LineRenderer>();
                lr.startWidth = 0.1f;
                lr.endWidth = 0.1f;
                lr.positionCount = 2;
                lr.SetPosition(0, transform.position);
                lr.SetPosition(1, node.transform.position);
                
                // 線の色を設定（黄色）
                lr.startColor = new Color(1f, 1f, 0f, 0.6f);
                lr.endColor = new Color(1f, 1f, 0f, 0.6f);
                
                // マテリアルを設定（デフォルトのSprite用）
                lr.material = new Material(Shader.Find("Sprites/Default"));
                
                // 描画順序を設定
                lr.sortingOrder = -2;
                
                lineRenderers.Add(lr);
            }
        }
    }
    
    // ギズモで接続を表示（エディタ上）
    private void OnDrawGizmos()
    {
        if (connectedNodes == null) return;
        
        Gizmos.color = Color.yellow;
        foreach (RoadNode node in connectedNodes)
        {
            if (node != null)
            {
                Gizmos.DrawLine(transform.position, node.transform.position);
            }
        }
    }
}

public enum NodeType
{
    Road,
    Home,
    Office
}


