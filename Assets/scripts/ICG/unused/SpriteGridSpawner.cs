using UnityEngine;

public class SpriteGridSpawner : MonoBehaviour
{
    public float spacing = 0.2f;

    private int[,] pixelMatrix = new int[8, 8]
    {
        {0,0,0,0,0,0,0,0},
        {0,0,0,0,0,0,0,0},
        {0,0,0,0,0,0,0,0},
        {0,0,0,0,0,0,0,0},
        {0,0,0,0,0,0,0,0},
        {0,0,0,0,0,0,0,0},
        {0,2,0,2,0,0,0,0},
        {1,1,1,1,1,1,1,1}
        
    };

    void Start()
    {
        Sprite cielo= cielo1.GeneratedSprite;

        Sprite piso = piso1.GeneratedSprite;

         Sprite casa = casa1.GeneratedSprite;

        if (cielo == null)
        {
            Debug.LogError("No se ha generado el sprite. Asegúrate de que el objeto con IntMatrixToSprite esté activo en la escena antes que este.");
            return;
        }

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if(pixelMatrix[x,y] == 0)
                {
                     GameObject spriteGO = new GameObject($"Sprite_{x}_{y}");
                SpriteRenderer renderer = spriteGO.AddComponent<SpriteRenderer>();
                renderer.sprite = cielo;

                // Asignar este GameObject como padre
                spriteGO.transform.parent = this.transform;

                // Posicionar localmente respecto al padre
                spriteGO.transform.localPosition = new Vector3( y * spacing,8 - x * spacing, 0f);

                }
                else if(pixelMatrix[x,y] == 1)
                {
                     GameObject spriteGO = new GameObject($"Sprite_{x}_{y}");
                SpriteRenderer renderer = spriteGO.AddComponent<SpriteRenderer>();
                renderer.sprite = piso;

                // Asignar este GameObject como padre
                spriteGO.transform.parent = this.transform;
                spriteGO.transform.localEulerAngles = new Vector3(0f, 0f, 180f);

                // Posicionar localmente respecto al padre
                spriteGO.transform.localPosition = new Vector3( y * spacing, 8 -x * spacing, 0f);

                }

                else if(pixelMatrix[x,y] == 2)
                {
                     GameObject spriteGO = new GameObject($"Sprite_{x}_{y}");
                SpriteRenderer renderer = spriteGO.AddComponent<SpriteRenderer>();
                renderer.sprite = casa;

                // Asignar este GameObject como padre
                spriteGO.transform.parent = this.transform;
                spriteGO.transform.localEulerAngles = new Vector3(0f, 0f, 180f);

                // Posicionar localmente respecto al padre
                spriteGO.transform.localPosition = new Vector3( y * spacing, 8 -x * spacing, 0f);

                }
               
            }
        }
    }
}