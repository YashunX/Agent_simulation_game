using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoadManager : MonoBehaviour
{
    [Header("Road Node Prefab")]
    public GameObject roadNodePrefab;
    
    [Header("Road Settings")]
    public int numberOfRoadNodes = 15;
    public float roadSpawnRadius = 10f;
    public float minNodeDistance = 1.5f;
    public int maxConnectionsPerNode = 4;
    public float maxConnectionDistance = 5f;
    
    [Header("References")]
    public List<RoadNode> allNodes = new List<RoadNode>();
    public List<RoadNode> homeNodes = new List<RoadNode>();
    public RoadNode officeNode;
    
    public void GenerateRoadNetwork(Vector2 officeCenter, List<Vector2> homePositions)
    {
        allNodes.Clear();
        homeNodes.Clear();
        
        // 1. オフィスノードを作成
        officeNode = CreateNode(officeCenter, NodeType.Office);
        officeNode.gameObject.name = "OfficeNode";
        
        // 2. 各家にノードを作成
        for (int i = 0; i < homePositions.Count; i++)
        {
            RoadNode homeNode = CreateNode(homePositions[i], NodeType.Home);
            homeNode.homeIndex = i;
            homeNode.gameObject.name = "HomeNode_" + i;
            homeNodes.Add(homeNode);
        }
        
        // 3. 道路ノードをランダム配置
        for (int i = 0; i < numberOfRoadNodes; i++)
        {
            Vector2 pos = FindValidRoadPosition();
            RoadNode roadNode = CreateNode(pos, NodeType.Road);
            roadNode.gameObject.name = "RoadNode_" + i;
        }
        
        // 4. ノード間の接続を作成
        ConnectNodes();
        
        // 5. 孤立したノードがないか確認して修正
        EnsureAllNodesConnected();
        
        // 6. 道路の線を描画
        DrawAllRoadLines();
    }
    
    private void DrawAllRoadLines()
    {
        // 少し遅延させて、すべてのノードが配置されてから線を描画
        StartCoroutine(DrawLinesAfterDelay());
    }
    
    private System.Collections.IEnumerator DrawLinesAfterDelay()
    {
        yield return new WaitForSeconds(0.1f);
        
        foreach (RoadNode node in allNodes)
        {
            node.DrawConnectionLines();
        }
    }
    
    private RoadNode CreateNode(Vector2 position, NodeType type)
    {
        GameObject nodeObj = Instantiate(roadNodePrefab, position, Quaternion.identity, transform);
        RoadNode node = nodeObj.GetComponent<RoadNode>();
        
        if (node == null)
        {
            node = nodeObj.AddComponent<RoadNode>();
        }
        
        // SpriteRendererを追加（視覚化用）
        SpriteRenderer sr = nodeObj.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = nodeObj.AddComponent<SpriteRenderer>();
            // 小さな円形スプライトを作成
            sr.sprite = CreateCircleSprite();
        }
        
        node.SetNodeType(type);
        allNodes.Add(node);
        
        return node;
    }
    
    private Vector2 FindValidRoadPosition()
    {
        int attempts = 0;
        Vector2 position;
        
        do
        {
            position = Random.insideUnitCircle * roadSpawnRadius;
            attempts++;
        } while (!IsPositionValid(position) && attempts < 100);
        
        return position;
    }
    
    private bool IsPositionValid(Vector2 position)
    {
        // 他のノードから最小距離を保つ
        foreach (RoadNode node in allNodes)
        {
            if (Vector2.Distance(position, node.transform.position) < minNodeDistance)
            {
                return false;
            }
        }
        return true;
    }
    
    private void ConnectNodes()
    {
        // 各ノードを近くのノードに接続
        foreach (RoadNode node in allNodes)
        {
            List<RoadNode> nearbyNodes = GetNearbyNodes(node, maxConnectionDistance);
            
            // 近くのノードをソート（距離順）
            nearbyNodes.Sort((a, b) => 
                Vector2.Distance(node.transform.position, a.transform.position)
                .CompareTo(Vector2.Distance(node.transform.position, b.transform.position))
            );
            
            // 最大接続数まで接続
            int connectionsAdded = 0;
            foreach (RoadNode nearbyNode in nearbyNodes)
            {
                if (connectionsAdded >= maxConnectionsPerNode) break;
                if (node.connectedNodes.Count >= maxConnectionsPerNode) break;
                if (nearbyNode.connectedNodes.Count >= maxConnectionsPerNode) continue;
                
                if (!node.connectedNodes.Contains(nearbyNode))
                {
                    node.connectedNodes.Add(nearbyNode);
                    nearbyNode.connectedNodes.Add(node);
                    connectionsAdded++;
                }
            }
        }
    }
    
    private List<RoadNode> GetNearbyNodes(RoadNode node, float maxDistance)
    {
        List<RoadNode> nearby = new List<RoadNode>();
        
        foreach (RoadNode other in allNodes)
        {
            if (other == node) continue;
            
            float distance = Vector2.Distance(node.transform.position, other.transform.position);
            if (distance <= maxDistance)
            {
                nearby.Add(other);
            }
        }
        
        return nearby;
    }
    
    private void EnsureAllNodesConnected()
    {
        // 各ノードが少なくとも1つの接続を持つことを確認
        foreach (RoadNode node in allNodes)
        {
            if (node.connectedNodes.Count == 0)
            {
                // 最も近いノードに強制接続
                RoadNode closest = FindClosestNode(node);
                if (closest != null)
                {
                    node.connectedNodes.Add(closest);
                    closest.connectedNodes.Add(node);
                }
            }
        }
    }
    
    private RoadNode FindClosestNode(RoadNode node)
    {
        RoadNode closest = null;
        float minDistance = float.MaxValue;
        
        foreach (RoadNode other in allNodes)
        {
            if (other == node) continue;
            
            float distance = Vector2.Distance(node.transform.position, other.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closest = other;
            }
        }
        
        return closest;
    }
    
    private Sprite CreateCircleSprite()
    {
        // 簡易的な円形スプライトを作成
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(16, 16));
                pixels[y * 32 + x] = distance < 12 ? Color.white : Color.clear;
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
    }
    
    public RoadNode GetHomeNode(int homeIndex)
    {
        foreach (RoadNode node in homeNodes)
        {
            if (node.homeIndex == homeIndex)
                return node;
        }
        return null;
    }
}


