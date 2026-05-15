using UnityEngine;

public class cielo1 : MonoBehaviour
{
    
    public static Sprite GeneratedSprite { get; private set; }

    void Awake()
    {
        GeneratedSprite = CreateSpriteFromIntMatrix();
    }

    // Mapa de colores para los valores enteros

    private Color[] colorMap = new Color[]
    {
        Color.black,   // 0
        Color.white,   // 1
        Color.red,     // 2
        Color.green,   // 3
        Color.blue,    // 4
        Color.yellow,  // 5
        Color.cyan,    // 6
        Color.magenta  // 7
    };

    // Matriz de enteros de 16x16
    private int[,] pixelMatrix = new int[16, 16]
    {
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,1,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,1,1,1,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,1,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,1,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,1,1,1,6,6},
        {6,6,6,6,6,6,1,6,6,6,6,6,1,6,6,6},
        {6,6,6,6,6,1,1,1,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,1,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6},
        {6,6,6,6,6,6,6,6,6,6,6,6,6,6,6,6}
    };

    
    Sprite CreateSpriteFromIntMatrix()
    {
        Texture2D texture = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                int colorIndex = Mathf.Clamp(pixelMatrix[y, x], 0, colorMap.Length - 1);
                pixels[y * 16 + x] = colorMap[colorIndex];
            }
        }

        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point; // Para pixel art
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);

       
    }
}