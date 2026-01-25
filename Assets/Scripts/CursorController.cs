using UnityEngine;

public class CursorController : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        // システムカーソルを非表示にする（オプション）
        // Cursor.visible = false;
    }

    private void Update()
    {
        // マウス位置をワールド座標に変換
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        transform.position = mousePos;
    }

    private void OnDestroy()
    {
        // カーソルを再表示
        Cursor.visible = true;
    }
}


