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
public class TiledProceduralCharacterController2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 5f;
    [SerializeField, Min(0.1f)] private float jumpVelocity = 8f;
    [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.12f;
    [SerializeField] private LayerMask groundLayerMask = Physics2D.DefaultRaycastLayers;

    [Header("Animation")]
    [SerializeField, Min(1)] private int pixelsPerUnit = 32;
    [SerializeField, Min(1f)] private float walkFramesPerSecond = 9f;

    private readonly List<Object> runtimeAssets = new List<Object>();
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private CapsuleCollider2D capsule;
    private Sprite idleFrame;
    private Sprite jumpFrame;
    private Sprite[] walkFrames;
    private float horizontalInput;
    private bool jumpQueued;
    private bool grounded;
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
        horizontalInput = ReadHorizontalInput();
        jumpQueued |= ReadJumpPressed();
        UpdateSprite();
    }

    private void FixedUpdate()
    {
        grounded = CheckGrounded();

        Vector2 velocity = body.linearVelocity;
        velocity.x = horizontalInput * moveSpeed;

        if (jumpQueued && grounded)
        {
            velocity.y = jumpVelocity;
            grounded = false;
        }

        body.linearVelocity = velocity;
        jumpQueued = false;
    }

    public void ResetToSpawn(Tilemap tilemap)
    {
        if (tilemap == null)
        {
            transform.position = new Vector3(0f, 2f, 0f);
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector3Int spawnCell = FindSpawnCell(tilemap);
        Vector3 spawnPosition = tilemap.GetCellCenterWorld(spawnCell) + Vector3.up * 0.52f;
        transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0f);
        body.linearVelocity = Vector2.zero;
    }

    private void ConfigurePhysics()
    {
        body.gravityScale = 3.2f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        capsule.direction = CapsuleDirection2D.Vertical;
        capsule.size = new Vector2(0.62f, 1.24f);
        capsule.offset = new Vector2(0f, 0.62f);

        spriteRenderer.sortingOrder = 20;
    }

    private Vector3Int FindSpawnCell(Tilemap tilemap)
    {
        BoundsInt bounds = tilemap.cellBounds;
        int preferredX = Mathf.RoundToInt((bounds.xMin + bounds.xMax) * 0.5f);

        for (int radius = 0; radius <= bounds.size.x; radius++)
        {
            int[] candidates = radius == 0 ? new[] { preferredX } : new[] { preferredX - radius, preferredX + radius };
            foreach (int x in candidates)
            {
                for (int y = bounds.yMax; y >= bounds.yMin; y--)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (tilemap.GetColliderType(cell) != Tile.ColliderType.None)
                    {
                        return cell;
                    }
                }
            }
        }

        return new Vector3Int(preferredX, bounds.yMin, 0);
    }

    private bool CheckGrounded()
    {
        Bounds bounds = capsule.bounds;
        Vector2 leftFoot = new Vector2(bounds.min.x + 0.08f, bounds.min.y + 0.02f);
        Vector2 centerFoot = new Vector2(bounds.center.x, bounds.min.y + 0.02f);
        Vector2 rightFoot = new Vector2(bounds.max.x - 0.08f, bounds.min.y + 0.02f);

        return RayHitsGround(leftFoot) || RayHitsGround(centerFoot) || RayHitsGround(rightFoot);
    }

    private bool RayHitsGround(Vector2 origin)
    {
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, groundLayerMask);
        return hit.collider != null && hit.collider != capsule;
    }

    private float ReadHorizontalInput()
    {
        float input = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return 0f;
        }

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            input -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            input += 1f;
        }
#else
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            input -= 1f;
        }

        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            input += 1f;
        }
#endif

        return Mathf.Clamp(input, -1f, 1f);
    }

    private bool ReadJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
#endif
    }

    private void UpdateSprite()
    {
        if (Mathf.Abs(horizontalInput) > 0.01f)
        {
            spriteRenderer.flipX = horizontalInput < 0f;
        }

        if (!grounded && jumpFrame != null)
        {
            spriteRenderer.sprite = jumpFrame;
            return;
        }

        if (Mathf.Abs(horizontalInput) > 0.01f && walkFrames != null && walkFrames.Length > 0)
        {
            animationTimer += Time.deltaTime * walkFramesPerSecond;
            int frameIndex = Mathf.FloorToInt(animationTimer) % walkFrames.Length;
            spriteRenderer.sprite = walkFrames[frameIndex];
            return;
        }

        animationTimer = 0f;
        spriteRenderer.sprite = idleFrame;
    }

    private void CreateRuntimeSprites()
    {
        idleFrame = CreateSprite("Player Idle", 0, false);
        jumpFrame = CreateSprite("Player Jump", 0, true);
        walkFrames = new[]
        {
            CreateSprite("Player Walk 0", -2, false),
            CreateSprite("Player Walk 1", 0, false),
            CreateSprite("Player Walk 2", 2, false),
            CreateSprite("Player Walk 3", 0, false)
        };

        spriteRenderer.sprite = idleFrame;
    }

    private Sprite CreateSprite(string spriteName, int stride, bool jumping)
    {
        const int width = 32;
        const int height = 48;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = spriteName + " Texture";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                texture.SetPixel(x, y, clear);
            }
        }

        DrawCharacter(texture, stride, jumping);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), pixelsPerUnit);
        sprite.name = spriteName;

        runtimeAssets.Add(texture);
        runtimeAssets.Add(sprite);

        return sprite;
    }

    private static void DrawCharacter(Texture2D texture, int stride, bool jumping)
    {
        Color outline = new Color32(31, 27, 28, 255);
        Color skin = new Color32(236, 185, 127, 255);
        Color hair = new Color32(70, 41, 33, 255);
        Color shirt = new Color32(49, 118, 202, 255);
        Color shirtLight = new Color32(77, 158, 229, 255);
        Color pants = new Color32(53, 74, 96, 255);
        Color boot = new Color32(40, 33, 32, 255);

        FillRect(texture, 12, 30, 8, 9, outline);
        FillRect(texture, 13, 31, 6, 7, skin);
        FillRect(texture, 12, 37, 8, 3, hair);
        FillRect(texture, 11, 28, 10, 4, hair);
        FillRect(texture, 15, 34, 2, 1, outline);
        FillRect(texture, 18, 34, 1, 1, outline);

        FillRect(texture, 10, 17, 12, 13, outline);
        FillRect(texture, 11, 18, 10, 11, shirt);
        FillRect(texture, 12, 25, 8, 3, shirtLight);

        if (jumping)
        {
            FillRect(texture, 6, 23, 5, 4, outline);
            FillRect(texture, 7, 24, 4, 2, skin);
            FillRect(texture, 21, 23, 5, 4, outline);
            FillRect(texture, 21, 24, 4, 2, skin);

            FillRect(texture, 11, 8, 5, 10, outline);
            FillRect(texture, 12, 9, 3, 9, pants);
            FillRect(texture, 17, 10, 5, 8, outline);
            FillRect(texture, 18, 11, 3, 7, pants);
            FillRect(texture, 9, 7, 7, 3, boot);
            FillRect(texture, 18, 8, 7, 3, boot);
            return;
        }

        int leftLegShift = stride < 0 ? -2 : stride > 0 ? 2 : 0;
        int rightLegShift = -leftLegShift;
        int leftArmShift = -rightLegShift;
        int rightArmShift = -leftArmShift;

        FillRect(texture, 7 + leftArmShift, 17, 5, 12, outline);
        FillRect(texture, 8 + leftArmShift, 18, 3, 10, skin);
        FillRect(texture, 21 + rightArmShift, 17, 5, 12, outline);
        FillRect(texture, 21 + rightArmShift, 18, 3, 10, skin);

        FillRect(texture, 11 + leftLegShift, 6, 5, 12, outline);
        FillRect(texture, 12 + leftLegShift, 7, 3, 11, pants);
        FillRect(texture, 17 + rightLegShift, 6, 5, 12, outline);
        FillRect(texture, 18 + rightLegShift, 7, 3, 11, pants);
        FillRect(texture, 9 + leftLegShift, 5, 8, 3, boot);
        FillRect(texture, 17 + rightLegShift, 5, 8, 3, boot);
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
