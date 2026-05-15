using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class TopDown2DCharacterController : MonoBehaviour
{
    private enum FacingDirection
    {
        Down,
        Up,
        Left,
        Right
    }

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 4.5f;

    [Header("Sprite")]
    [SerializeField, Min(1)] private int pixelsPerUnit = 64;
    [SerializeField, Min(1f)] private float framesPerSecond = 8f;

    private readonly List<Object> runtimeAssets = new List<Object>();
    private readonly Dictionary<FacingDirection, Sprite[]> walkFrames = new Dictionary<FacingDirection, Sprite[]>();

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private CapsuleCollider2D capsule;
    private Vector2 movementInput;
    private FacingDirection facingDirection = FacingDirection.Down;
    private float animationTimer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        capsule = GetComponent<CapsuleCollider2D>();

        ConfigurePhysics();
        CreateRuntimeSprites();
    }

    private void OnDestroy()
    {
        foreach (Object runtimeAsset in runtimeAssets)
        {
            DestroyRuntimeObject(runtimeAsset);
        }

        runtimeAssets.Clear();
    }

    private void Update()
    {
        movementInput = ReadMovementInput();
        UpdateFacingDirection();
        UpdateSprite();
    }

    private void FixedUpdate()
    {
        body.linearVelocity = movementInput * moveSpeed;
    }

    public void ResetToPath(Tilemap tilemap)
    {
        if (tilemap == null)
        {
            transform.position = Vector3.zero;
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector3Int spawnCell = FindNearestPathCell(tilemap);
        Vector3 spawnPosition = tilemap.GetCellCenterWorld(spawnCell);
        transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0f);
        body.linearVelocity = Vector2.zero;
    }

    private void ConfigurePhysics()
    {
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        capsule.direction = CapsuleDirection2D.Vertical;
        capsule.size = new Vector2(0.58f, 0.74f);
        capsule.offset = new Vector2(0f, 0.04f);

        spriteRenderer.sortingOrder = 30;
    }

    private Vector3Int FindNearestPathCell(Tilemap tilemap)
    {
        BoundsInt bounds = tilemap.cellBounds;
        int centerX = Mathf.RoundToInt((bounds.xMin + bounds.xMax) * 0.5f);
        int centerY = Mathf.RoundToInt((bounds.yMin + bounds.yMax) * 0.5f);

        Vector3Int bestCell = new Vector3Int(centerX, centerY, 0);
        int bestDistance = int.MaxValue;

        for (int y = bounds.yMin; y < bounds.yMax; y++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!tilemap.HasTile(cell) || tilemap.GetColliderType(cell) != Tile.ColliderType.None)
                {
                    continue;
                }

                int distance = Mathf.Abs(x - centerX) + Mathf.Abs(y - centerY);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestCell = cell;
                }
            }
        }

        return bestCell;
    }

    private Vector2 ReadMovementInput()
    {
        Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return Vector2.zero;
        }

        if (keyboard.aKey.isPressed)
        {
            input.x -= 1f;
        }

        if (keyboard.dKey.isPressed)
        {
            input.x += 1f;
        }

        if (keyboard.sKey.isPressed)
        {
            input.y -= 1f;
        }

        if (keyboard.wKey.isPressed)
        {
            input.y += 1f;
        }
#else
        if (Input.GetKey(KeyCode.A))
        {
            input.x -= 1f;
        }

        if (Input.GetKey(KeyCode.D))
        {
            input.x += 1f;
        }

        if (Input.GetKey(KeyCode.S))
        {
            input.y -= 1f;
        }

        if (Input.GetKey(KeyCode.W))
        {
            input.y += 1f;
        }
#endif

        return input.sqrMagnitude > 1f ? input.normalized : input;
    }

    private void UpdateFacingDirection()
    {
        if (movementInput.sqrMagnitude <= 0.001f)
        {
            return;
        }

        if (Mathf.Abs(movementInput.x) > Mathf.Abs(movementInput.y))
        {
            facingDirection = movementInput.x < 0f ? FacingDirection.Left : FacingDirection.Right;
        }
        else
        {
            facingDirection = movementInput.y < 0f ? FacingDirection.Down : FacingDirection.Up;
        }
    }

    private void UpdateSprite()
    {
        if (!walkFrames.TryGetValue(facingDirection, out Sprite[] frames) || frames.Length == 0)
        {
            return;
        }

        if (movementInput.sqrMagnitude > 0.001f)
        {
            animationTimer += Time.deltaTime * framesPerSecond;
        }
        else
        {
            animationTimer = 0f;
        }

        int frameIndex = Mathf.FloorToInt(animationTimer) % frames.Length;
        spriteRenderer.sprite = frames[frameIndex];
    }

    private void CreateRuntimeSprites()
    {
        walkFrames[FacingDirection.Down] = new[]
        {
            CreateSprite("TopDown Player Down 0", FacingDirection.Down, -1),
            CreateSprite("TopDown Player Down 1", FacingDirection.Down, 1)
        };
        walkFrames[FacingDirection.Up] = new[]
        {
            CreateSprite("TopDown Player Up 0", FacingDirection.Up, -1),
            CreateSprite("TopDown Player Up 1", FacingDirection.Up, 1)
        };
        walkFrames[FacingDirection.Left] = new[]
        {
            CreateSprite("TopDown Player Left 0", FacingDirection.Left, -1),
            CreateSprite("TopDown Player Left 1", FacingDirection.Left, 1)
        };
        walkFrames[FacingDirection.Right] = new[]
        {
            CreateSprite("TopDown Player Right 0", FacingDirection.Right, -1),
            CreateSprite("TopDown Player Right 1", FacingDirection.Right, 1)
        };

        spriteRenderer.sprite = walkFrames[FacingDirection.Down][0];
    }

    private Sprite CreateSprite(string spriteName, FacingDirection direction, int step)
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = spriteName + " Texture";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                texture.SetPixel(x, y, clear);
            }
        }

        DrawCharacter(texture, direction, step);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sprite.name = spriteName;

        runtimeAssets.Add(texture);
        runtimeAssets.Add(sprite);

        return sprite;
    }

    private static void DrawCharacter(Texture2D texture, FacingDirection direction, int step)
    {
        Color shadow = new Color32(25, 22, 24, 110);
        Color outline = new Color32(28, 25, 28, 255);
        Color skin = new Color32(229, 178, 126, 255);
        Color hair = new Color32(74, 48, 38, 255);
        Color shirt = new Color32(62, 132, 205, 255);
        Color shirtLight = new Color32(90, 172, 232, 255);
        Color pants = new Color32(48, 70, 95, 255);
        Color boot = new Color32(34, 30, 31, 255);

        FillEllipse(texture, 32, 21, 18, 7, shadow, 0.55f);

        bool horizontal = direction == FacingDirection.Left || direction == FacingDirection.Right;
        int side = direction == FacingDirection.Left ? -1 : 1;
        int footA = step;
        int footB = -step;

        FillEllipse(texture, 32, 35, 12, 16, outline, 1f);
        FillEllipse(texture, 32, 35, 10, 14, shirt, 1f);
        FillRect(texture, 26, 39, 12, 4, shirtLight);

        FillEllipse(texture, 32, 49, 11, 10, outline, 1f);
        FillEllipse(texture, 32, 48, 9, 8, skin, 1f);

        if (direction == FacingDirection.Up)
        {
            FillEllipse(texture, 32, 50, 11, 9, hair, 1f);
            FillRect(texture, 25, 48, 14, 4, hair);
        }
        else if (horizontal)
        {
            FillEllipse(texture, 32 - side * 2, 50, 10, 9, hair, 1f);
            FillRect(texture, 31 + side * 2, 47, 2, 2, outline);
        }
        else
        {
            FillRect(texture, 25, 51, 14, 4, hair);
            FillRect(texture, 28, 48, 2, 2, outline);
            FillRect(texture, 35, 48, 2, 2, outline);
        }

        if (horizontal)
        {
            FillEllipse(texture, 32 - side * 8, 34 + footA, 4, 9, outline, 1f);
            FillEllipse(texture, 32 - side * 8, 34 + footA, 3, 7, skin, 1f);
            FillEllipse(texture, 32 + side * 8, 34 + footB, 4, 9, outline, 1f);
            FillEllipse(texture, 32 + side * 8, 34 + footB, 3, 7, skin, 1f);

            FillEllipse(texture, 29, 20 + footA, 5, 8, pants, 1f);
            FillEllipse(texture, 35, 20 + footB, 5, 8, pants, 1f);
            FillRect(texture, 25, 14 + footA, 8, 4, boot);
            FillRect(texture, 33, 14 + footB, 8, 4, boot);
        }
        else
        {
            FillEllipse(texture, 23 + footA, 34, 5, 9, outline, 1f);
            FillEllipse(texture, 23 + footA, 34, 4, 7, skin, 1f);
            FillEllipse(texture, 41 + footB, 34, 5, 9, outline, 1f);
            FillEllipse(texture, 41 + footB, 34, 4, 7, skin, 1f);

            FillEllipse(texture, 27 + footA, 20, 5, 8, pants, 1f);
            FillEllipse(texture, 37 + footB, 20, 5, 8, pants, 1f);
            FillRect(texture, 22 + footA, 14, 9, 4, boot);
            FillRect(texture, 34 + footB, 14, 9, 4, boot);
        }
    }

    private static void FillRect(Texture2D texture, int x, int y, int width, int height, Color color)
    {
        for (int py = y; py < y + height; py++)
        {
            for (int px = x; px < x + width; px++)
            {
                if (px >= 0 && py >= 0 && px < texture.width && py < texture.height)
                {
                    texture.SetPixel(px, py, color);
                }
            }
        }
    }

    private static void FillEllipse(Texture2D texture, int centerX, int centerY, int radiusX, int radiusY, Color color, float alpha)
    {
        float radiusXSquared = radiusX * radiusX;
        float radiusYSquared = radiusY * radiusY;

        for (int y = -radiusY; y <= radiusY; y++)
        {
            for (int x = -radiusX; x <= radiusX; x++)
            {
                float value = x * x / radiusXSquared + y * y / radiusYSquared;
                if (value <= 1f)
                {
                    BlendPixel(texture, centerX + x, centerY + y, color, alpha);
                }
            }
        }
    }

    private static void BlendPixel(Texture2D texture, int x, int y, Color color, float alpha)
    {
        if (x < 0 || y < 0 || x >= texture.width || y >= texture.height)
        {
            return;
        }

        Color current = texture.GetPixel(x, y);
        texture.SetPixel(x, y, Color.Lerp(current, color, Mathf.Clamp01(alpha)));
    }

    private static void DestroyRuntimeObject(Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}
