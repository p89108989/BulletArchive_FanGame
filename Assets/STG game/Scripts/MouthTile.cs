using UnityEngine;

// BA 角色的嘴型編號 (動畫事件 SetMouthTile 的參數)：百位數 = 第幾欄 (嘴型種類)、個位數 = 由上往下第幾列 (張開程度)，
// 都從 0 起算，對應 8×8 的共用嘴型圖集 (Character_Mouth 等)。
// 圖集每一欄是同一種嘴型、往下越張越開，所以說話時 401 ⇄ 402 就是同一種嘴型小開 ⇄ 大一點
public static class MouthTile
{
    public const int GridSize = 8;

    public static bool IsValid(int code)
    {
        int column = code / 100;
        int row = code % 100;
        return code >= 0 && column < GridSize && row < GridSize;
    }

    // BA EyeMouth 材質的預設嘴型是 _MouthTileTex 的位移 (MouthDefaultUV)：左下為原點、一格 1/8，指的是那一格的左下角。
    // 轉成以左上為原點的編號
    public static int FromUvOffset(Vector2 offset)
    {
        int column = Mathf.Clamp(Mathf.RoundToInt(offset.x * GridSize), 0, GridSize - 1);
        int rowFromBottom = Mathf.Clamp(Mathf.RoundToInt(offset.y * GridSize), 0, GridSize - 1);
        return column * 100 + (GridSize - 1 - rowFromBottom);
    }

    // 圖集上的像素範圍，原點在左上 (圖片裁切用)；atlasSize 為圖集邊長 (正方形)
    public static RectInt ToAtlasPixels(int code, int atlasSize)
    {
        int tileSize = atlasSize / GridSize;
        int column = code / 100;
        int row = code % 100;
        return new RectInt(column * tileSize, row * tileSize, tileSize, tileSize);
    }
}
