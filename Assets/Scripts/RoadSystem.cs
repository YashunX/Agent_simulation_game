using System.Collections.Generic;
using UnityEngine;

public class RoadSystem : MonoBehaviour
{
    [Header("Road Settings")]
    public int numberOfMainRoads = 8; // 主要道路の数
    public int numberOfRoadSegments = 40;
    public float segmentLength = 1.5f;
    public float roadWidth = 0.4f;
    public int branchProbability = 40; // %
    public int maxBranches = 15;
    public int crossConnectionProbability = 30; // 交差接続の確率
    public Color roadColor = new Color(0.4f, 0.4f, 0.4f, 1f);
    
    private List<GameObject> roadObjects = new List<GameObject>();
    private List<Vector2> roadPoints = new List<Vector2>();
    private List<RoadSegment> roadSegments = new List<RoadSegment>();
    
    private class RoadSegment
    {
        public Vector2 start;
        public Vector2 end;
        
        public RoadSegment(Vector2 s, Vector2 e)
        {
            start = s;
            end = e;
        }
    }
    
    public void GenerateRoads()
    {
        // 既存の道路を削除
        foreach (GameObject road in roadObjects)
        {
            if (road != null) Destroy(road);
        }
        roadObjects.Clear();
        roadPoints.Clear();
        roadSegments.Clear();
        
        // 中心から道路を生成
        GenerateRandomRoadNetwork();
        
        // 道路セグメントを描画
        DrawRoadSegments();
    }
    
    private void GenerateRandomRoadNetwork()
    {
        // 画面全体にグリッド状のポイントを配置（間隔を広げる）
        float gridSpacing = 5f;
        List<Vector2> gridPoints = new List<Vector2>();
        
        for (float x = -10f; x <= 10f; x += gridSpacing)
        {
            for (float y = -10f; y <= 10f; y += gridSpacing)
            {
                // ランダムにオフセット
                Vector2 point = new Vector2(
                    x + Random.Range(-1f, 1f),
                    y + Random.Range(-1f, 1f)
                );
                gridPoints.Add(point);
            }
        }
        
        // グリッドポイントから道路を生成（数を減らす）
        foreach (Vector2 point in gridPoints)
        {
            // 各ポイントから1-2方向のみに道路を伸ばす
            int directions = Random.Range(1, 3);
            
            for (int i = 0; i < directions; i++)
            {
                float angle = Random.Range(0f, 360f);
                Vector2 direction = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );
                
                Vector2 currentPos = point;
                int segmentCount = Random.Range(4, 10);
                
                for (int j = 0; j < segmentCount; j++)
                {
                    // 方向を少し変更
                    angle += Random.Range(-20f, 20f);
                    direction = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );
                    
                    Vector2 nextPos = currentPos + direction * segmentLength;
                    
                    // 画面外に出ないように制限
                    if (nextPos.x < -11f || nextPos.x > 11f || nextPos.y < -11f || nextPos.y > 11f)
                    {
                        break;
                    }
                    
                    // セグメントを追加
                    roadSegments.Add(new RoadSegment(currentPos, nextPos));
                    roadPoints.Add(currentPos);
                    roadPoints.Add(nextPos);
                    
                    currentPos = nextPos;
                }
            }
        }
        
        // 追加の横断道路を減らす
        CreateCrossRoads();
    }
    
    private void CreateCrossConnection(Vector2 point)
    {
        // 近くの道路ポイントを探して接続
        Vector2 nearestPoint = Vector2.zero;
        float minDistance = float.MaxValue;
        
        foreach (Vector2 roadPoint in roadPoints)
        {
            float distance = Vector2.Distance(point, roadPoint);
            if (distance > 2f && distance < 6f && distance < minDistance)
            {
                minDistance = distance;
                nearestPoint = roadPoint;
            }
        }
        
        if (minDistance < 6f)
        {
            roadSegments.Add(new RoadSegment(point, nearestPoint));
        }
    }
    
    private void CreateCrossRoads()
    {
        // 横断道路の数を減らす
        int crossRoadCount = Random.Range(3, 6);
        
        for (int i = 0; i < crossRoadCount; i++)
        {
            if (roadPoints.Count < 2) break;
            
            Vector2 point1 = roadPoints[Random.Range(0, roadPoints.Count)];
            Vector2 point2 = Vector2.zero;
            float bestDistance = 0;
            
            // 適度な距離のポイントを探す
            foreach (Vector2 point in roadPoints)
            {
                float distance = Vector2.Distance(point1, point);
                if (distance > 4f && distance < 9f && distance > bestDistance)
                {
                    bestDistance = distance;
                    point2 = point;
                }
            }
            
            if (bestDistance > 0)
            {
                roadSegments.Add(new RoadSegment(point1, point2));
            }
        }
    }
    
    private bool IsTooCloseToExistingRoad(Vector2 point, float minDistance)
    {
        foreach (Vector2 existingPoint in roadPoints)
        {
            if (Vector2.Distance(point, existingPoint) < minDistance)
            {
                return true;
            }
        }
        return false;
    }
    
    private void DrawRoadSegments()
    {
        foreach (RoadSegment segment in roadSegments)
        {
            CreateRoadSegment(segment.start, segment.end);
        }
    }
    
    private void CreateRoadSegment(Vector2 start, Vector2 end)
    {
        GameObject roadObj = new GameObject("RoadSegment");
        roadObj.transform.SetParent(transform);
        
        LineRenderer lr = roadObj.AddComponent<LineRenderer>();
        lr.startWidth = roadWidth;
        lr.endWidth = roadWidth;
        lr.positionCount = 2;
        lr.SetPosition(0, new Vector3(start.x, start.y, 0));
        lr.SetPosition(1, new Vector3(end.x, end.y, 0));
        
        lr.startColor = roadColor;
        lr.endColor = roadColor;
        
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.sortingOrder = -2;
        
        roadObjects.Add(roadObj);
    }
    
    
    // 最も近い道路上の位置を取得
    public Vector2 GetNearestRoadPosition(Vector2 position)
    {
        if (roadSegments.Count == 0)
        {
            return position;
        }
        
        float minDistance = float.MaxValue;
        Vector2 nearestPoint = position;
        
        // 各道路セグメントに対して最も近い点を見つける
        foreach (RoadSegment segment in roadSegments)
        {
            Vector2 closestPoint = GetClosestPointOnLine(segment.start, segment.end, position);
            float distance = Vector2.Distance(position, closestPoint);
            
            if (distance < minDistance)
            {
                minDistance = distance;
                nearestPoint = closestPoint;
            }
        }
        
        return nearestPoint;
    }
    
    private Vector2 GetClosestPointOnLine(Vector2 lineStart, Vector2 lineEnd, Vector2 point)
    {
        Vector2 line = lineEnd - lineStart;
        float lineLength = line.magnitude;
        line.Normalize();
        
        Vector2 v = point - lineStart;
        float d = Vector2.Dot(v, line);
        d = Mathf.Clamp(d, 0f, lineLength);
        
        return lineStart + line * d;
    }
    
    // 道路に沿った次の目標地点を取得
    public Vector2 GetNextRoadPoint(Vector2 current, Vector2 target)
    {
        Vector2 currentRoad = GetNearestRoadPosition(current);
        Vector2 targetRoad = GetNearestRoadPosition(target);
        
        // 目標に向かって道路上を移動
        Vector2 direction = (targetRoad - currentRoad).normalized;
        Vector2 nextPoint = currentRoad + direction * segmentLength;
        
        // 次の地点も道路上にスナップ
        return GetNearestRoadPosition(nextPoint);
    }
}

