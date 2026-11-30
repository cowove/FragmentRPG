using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FragmentRPG
{
    /// <summary>
    /// Top-down 2D 플레이어 이동, 충돌 처리, 부드러운 카메라 추적,
    /// 그리고 공중에 살짝 떠서 위아래로 둥실거리는 모션 + 높이에 연동되는 바닥 그림자 연출 컨트롤러.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("플레이어 이동 속도")]
        [SerializeField] private float moveSpeed = 5.8f;

        [Tooltip("대화나 퍼즐 진행 중 이동 잠금 여부")]
        [SerializeField] private bool isMovementLocked = false;

        // 씬 직렬화 캐시에 이전 큰 값이 남지 않도록 코드 상수로 정밀 튜닝
        private const float BaseHoverHeight = 0.06f;
        private const float IdleFloatSpeed = 2.6f;
        private const float IdleFloatAmplitude = 0.028f;
        private const float WalkFloatSpeed = 8.0f;
        private const float WalkFloatAmplitude = 0.038f;
        private const float WalkTiltAngle = 4.5f;
        private static readonly Vector2 ShadowOffset = new Vector2(0f, -0.39f);
        private static readonly Vector2 ShadowBaseScale = new Vector2(0.56f, 0.22f);

        [Header("Camera Follow Settings (넓어진 맵 카메라 추적)")]
        [SerializeField] private bool enableCameraFollow = true;
        [SerializeField] private float cameraSmoothSpeed = 7.5f;
        [SerializeField] private Vector2 cameraBoundsMin = new Vector2(-2.2f, -1.8f);
        [SerializeField] private Vector2 cameraBoundsMax = new Vector2(4.4f, 1.8f);

        private Rigidbody2D rb;
        private SpriteRenderer visualRenderer;
        private Transform visualBodyTransform;
        private Transform shadowTransform;
        private SpriteRenderer shadowRenderer;

        private Vector2 moveInput;
        private Vector2 lastLookDirection = Vector2.down;
        private float floatTimer = 0f;
        private float currentTilt = 0f;

        public Vector2 LastLookDirection => lastLookDirection;
        public bool IsMovementLocked
        {
            get => isMovementLocked;
            set
            {
                isMovementLocked = value;
                if (isMovementLocked && rb != null)
                {
                    moveInput = Vector2.zero;
                    rb.linearVelocity = Vector2.zero;
                }
            }
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ConfigureRigidbody();
            SetupFloatingVisualAndShadow();
        }

        private void Reset()
        {
            rb = GetComponent<Rigidbody2D>();
            ConfigureRigidbody();
        }

        private void ConfigureRigidbody()
        {
            if (rb == null) return;

            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        /// <summary>
        /// 물리 본체(Player)와 시각 본체(VisualBody)를 분리하고,
        /// 발밑에 부드러운 타원형 동적 그림자(GroundShadow)를 자동 생성합니다.
        /// </summary>
        private void SetupFloatingVisualAndShadow()
        {
            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();

            // 1. VisualBody 자식 생성 (위아래 부유 & 기울기 애니메이션 전용)
            Transform existingVisual = transform.Find("VisualBody");
            if (existingVisual == null)
            {
                GameObject visualObj = new GameObject("VisualBody");
                visualObj.transform.SetParent(transform, false);
                visualObj.transform.localPosition = new Vector3(0f, BaseHoverHeight, 0f);
                visualBodyTransform = visualObj.transform;

                visualRenderer = visualObj.AddComponent<SpriteRenderer>();
                if (rootSr != null)
                {
                    visualRenderer.sprite = rootSr.sprite;
                    visualRenderer.color = rootSr.color;
                    visualRenderer.sortingLayerID = rootSr.sortingLayerID;
                    visualRenderer.sortingOrder = rootSr.sortingOrder;
                    rootSr.enabled = false; // 원본 렌더러 숨기고 VisualBody만 표시
                }
            }
            else
            {
                visualBodyTransform = existingVisual;
                visualRenderer = existingVisual.GetComponent<SpriteRenderer>();
                if (rootSr != null) rootSr.enabled = false;
            }

            // 2. GroundShadow 자식 생성 (바닥에 고정되어 높이에 따라 크기·투명도가 변하는 그림자)
            Transform existingShadow = transform.Find("GroundShadow");
            if (existingShadow == null)
            {
                GameObject shadowObj = new GameObject("GroundShadow");
                shadowObj.transform.SetParent(transform, false);
                shadowObj.transform.localPosition = new Vector3(ShadowOffset.x, ShadowOffset.y, 0f);
                shadowObj.transform.localScale = new Vector3(ShadowBaseScale.x, ShadowBaseScale.y, 1f);
                shadowTransform = shadowObj.transform;

                shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
                shadowRenderer.sprite = CreateSoftShadowSprite();
                shadowRenderer.color = new Color(0f, 0f, 0f, 0.42f);
                if (visualRenderer != null)
                {
                    shadowRenderer.sortingLayerID = visualRenderer.sortingLayerID;
                    shadowRenderer.sortingOrder = visualRenderer.sortingOrder - 1;
                }
            }
            else
            {
                shadowTransform = existingShadow;
                shadowRenderer = existingShadow.GetComponent<SpriteRenderer>();
            }
        }

        private Sprite CreateSoftShadowSprite()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / maxR;
                    float dy = (y - c) / maxR;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        // 중심부가 또렷하고 바깥만 부드럽게 떨어지는 2D RPG 타원 그림자
                        float alpha = dist < 0.65f ? 0.92f : Mathf.Clamp01((1f - dist) / 0.35f) * 0.92f;
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        public void SetCameraBounds(Vector2 minBounds, Vector2 maxBounds, bool snapImmediately = true)
        {
            cameraBoundsMin = minBounds;
            cameraBoundsMax = maxBounds;

            if (snapImmediately && Camera.main != null)
            {
                Vector3 targetPos = GetClampedCameraPosition(transform.position);
                Camera.main.transform.position = targetPos;
            }
        }

        private void Update()
        {
            if (isMovementLocked)
            {
                moveInput = Vector2.zero;
                UpdateFloatingAndShadow(false);
                return;
            }

            Vector2 rawInput = ReadMovementInput();
            moveInput = rawInput.normalized;

            bool isMoving = moveInput.sqrMagnitude > 0.01f;
            if (isMoving)
            {
                lastLookDirection = moveInput;

                if (visualRenderer != null && Mathf.Abs(moveInput.x) > 0.05f)
                {
                    visualRenderer.flipX = moveInput.x < 0f;
                }
            }

            UpdateFloatingAndShadow(isMoving);
        }

        /// <summary>
        /// 캐릭터가 공중에 살짝 떠서 위아래로 둥실거리는 모션과
        /// 높이에 따라 크기·농도가 자연스럽게 반응하는 바닥 그림자를 업데이트합니다.
        /// </summary>
        private void UpdateFloatingAndShadow(bool isMoving)
        {
            float speed = isMoving ? WalkFloatSpeed : IdleFloatSpeed;
            float amp = isMoving ? WalkFloatAmplitude : IdleFloatAmplitude;

            floatTimer += Time.deltaTime * speed;
            float wave = Mathf.Sin(floatTimer); // -1 ~ +1
            float hoverY = BaseHoverHeight + (wave * amp);

            // 이동 시 진행 방향으로 살짝 기울어지는 생동감 추가
            float targetTilt = isMoving ? (-moveInput.x * WalkTiltAngle) : 0f;
            currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * 10f);

            if (visualBodyTransform != null)
            {
                visualBodyTransform.localPosition = new Vector3(0f, hoverY, 0f);
                visualBodyTransform.localRotation = Quaternion.Euler(0f, 0f, currentTilt);
            }

            // 높이(wave)에 반비례해 그림자 크기 & 투명도 연동 (높이 뜰수록 그림자가 작고 연해짐)
            if (shadowTransform != null)
            {
                float heightRatio = (wave + 1f) * 0.5f; // 0(가장 낮음) ~ 1(가장 높음)
                float scaleFactor = Mathf.Lerp(1.06f, 0.86f, heightRatio);
                shadowTransform.localPosition = new Vector3(ShadowOffset.x, ShadowOffset.y, 0f);
                shadowTransform.localScale = new Vector3(
                    ShadowBaseScale.x * scaleFactor,
                    ShadowBaseScale.y * scaleFactor,
                    1f
                );

                if (shadowRenderer != null)
                {
                    float alpha = Mathf.Lerp(0.58f, 0.36f, heightRatio);
                    shadowRenderer.color = new Color(0f, 0f, 0f, alpha);
                }
            }
        }

        private void LateUpdate()
        {
            if (!enableCameraFollow || Camera.main == null) return;

            Vector3 desiredPos = GetClampedCameraPosition(transform.position);
            Camera.main.transform.position = Vector3.Lerp(
                Camera.main.transform.position,
                desiredPos,
                Time.deltaTime * cameraSmoothSpeed
            );
        }

        private Vector3 GetClampedCameraPosition(Vector3 targetWorldPos)
        {
            float desiredX = Mathf.Clamp(targetWorldPos.x - 0.9f, cameraBoundsMin.x, cameraBoundsMax.x);
            float desiredY = Mathf.Clamp(targetWorldPos.y, cameraBoundsMin.y, cameraBoundsMax.y);
            return new Vector3(desiredX, desiredY, -10f);
        }

        private Vector2 ReadMovementInput()
        {
            float horizontal = 0f;
            float vertical = 0f;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;
            }
            return new Vector2(horizontal, vertical);
#elif ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                horizontal = Input.GetAxisRaw("Horizontal");
                vertical = Input.GetAxisRaw("Vertical");
            }
            catch
            {
            }
            return new Vector2(horizontal, vertical);
#else
            return Vector2.zero;
#endif
        }

        private void FixedUpdate()
        {
            if (isMovementLocked)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            rb.linearVelocity = moveInput * moveSpeed;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Debug.Log($"[PlayerController] 충돌 감지: {collision.gameObject.name}");
        }
    }
}
