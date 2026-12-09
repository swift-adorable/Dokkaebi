using UnityEngine;

/// <summary>
/// 플레이어 이동 전담. Rigidbody 속도 기반이며 물리 갱신 주기에 맞춰 적용한다.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody rb;
    private Vector2 input;

    /// <summary>현재 입력이 가리키는 이동 방향(XZ 평면, 정규화 전).</summary>
    /// <summary>
    /// 움직일 방향(세계) — 입력을 카메라가 돌아간 만큼 돌린다 (v8 · 시점 C: 카메라를 35° 돌려 위 키가 화면 위로 가게).
    /// </summary>
    public Vector3 MoveDirection
    {
        get
        {
            var flat = new Vector3(input.x, 0f, input.y);
            Camera c = Camera.main;
            return c != null ? Quaternion.Euler(0f, c.transform.eulerAngles.y, 0f) * flat : flat;
        }
    }

    /// <summary>true인 동안 이동 입력을 무시한다. 대시가 속도를 점유할 때 사용한다.</summary>
    public bool IsLocked { get; set; }

    public float MoveSpeed => moveSpeed;

    /// <summary>
    /// 이동 속도 배율. 장비의 기동 옵션과 과중량이 곱해진 값이다.
    /// PlayerLoadout이 넣어준다. (docs/Dokkaebi_Equipment_System.md 「무게와 칸」)
    /// </summary>
    public float SpeedScale { get; set; } = 1f;

    /// <summary>배율이 적용된 실제 이동 속도.</summary>
    /// <summary>
    /// 실제 속도 = 기본 × 장비·생존(SpeedScale) × 상태이상.
    ///
    /// 【두 축을 나눠 둔다.】 SpeedScale은 PlayerLoadout이 0.25초마다
    /// 장비·과중량·탈수를 합쳐 쓴다 — 드물게 바뀌는 것들이다.
    /// 상태이상(냉각·가속·쇠약·동결)은 초 단위로 바뀌므로 여기서 매 프레임
    /// 읽는다. 한 축에 섞으면 냉각이 0.25초 늦게 풀리거나, 반대로 장비
    /// 합산을 매 프레임 하게 된다.
    ///
    /// 이 곱셈이 없던 동안 냉각의 감속도 동결의 정지도, 8-C의 가속·쇠약도
    /// 플레이어에게 전혀 닿지 않았다. 상태 줄에만 떠 있었다.
    /// </summary>
    public float EffectiveSpeed => moveSpeed * Mathf.Max(0f, SpeedScale) * StatusScale * DebugSpeedScale;

    /// <summary>
    /// 디버그 창의 「이동 속도」 배수 (2026-12-07 사용자 「디버그에 이동속도 빨라지게」) — 넓은 맵을 빨리 둘러보려고.
    /// 개발 빌드 · 에디터의 디버그 창만 바꾼다. 출시 빌드에서는 늘 1. 씬을 옮겨도 남는다(static).
    /// </summary>
    public static float DebugSpeedScale { get; set; } = 1f;

    /// <summary>상태이상이 곱하는 속도. 행동 불능이면 0이다.</summary>
    public float StatusScale => health != null ? health.Status.SpeedMultiplier : 1f;

    private Health health;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        health = GetComponent<Health>();

        // 【높이를 묶는다】 (결정 2-131) — 중력을 쓰지 않는데 위아래 속도는 그대로 두어서, 적 · 덩어리 모서리에
        // 한 번 밀려 올라가면 내려오지 않고 계속 떠올랐다(「캐릭터가 하늘을 나는 듯」). 땅은 평평하므로 높이를 묶는다.
        rb.constraints |= RigidbodyConstraints.FreezePositionY;
    }

    /// <summary>입력을 갱신한다. 실제 물리 적용은 FixedUpdate에서 일어난다.</summary>
    public void SetInput(Vector2 moveInput)
    {
        input = moveInput;
    }

    private void FixedUpdate()
    {
        if (IsLocked)
            return;

        Vector3 direction = MoveDirection;

        float speed = EffectiveSpeed;

        // 높이는 묶여 있다(Awake) — 위아래 속도는 늘 0.
        rb.linearVelocity = LandStep(rb.position, new Vector3(direction.x * speed, 0f, direction.z * speed));
    }

    /// <summary>물가 걸음 (결정 2-179) — 물로 들어가는 속도를 걸러 물가를 따라 미끄러지게. 다리 · 징검돌 · 잔교 위는 그대로. 장 맵이 없으면(소굴) 그대로.</summary>
    public static Vector3 LandStep(Vector3 pos, Vector3 velocity)
    {
        ZoneMap zm = ZoneMap.Current;
        return zm != null ? WaterWalk.Filter(zm.Map, pos, velocity) : velocity;
    }

    /// <summary>수평 속도를 즉시 0으로 만든다.</summary>
    public void StopHorizontal()
    {
        rb.linearVelocity = Vector3.zero;
    }
}
