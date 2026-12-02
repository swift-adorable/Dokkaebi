using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 주변에 적을 주기적으로 생성한다. 생성은 오브젝트 풀을 경유한다.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private GameObject enemyPrefab;

    [Tooltip("원거리 적 프리팹. 비워 두면 근접만 나온다. "
             + "「Dokkaebi/Enemy/원거리 적 프리팹 생성」으로 만든다.")]
    [SerializeField] private GameObject rangedEnemyPrefab;

    [Tooltip("원거리 적이 나올 비율(0~1). 근접만 나오면 전투가 "
             + "「붙는다 / 뺀다」 두 동작으로 끝난다.")]
    [Range(0f, 1f)]
    [SerializeField] private float rangedRatio = 0.35f;

    [Tooltip("비워두면 씬에서 PlayerMovement를 가진 오브젝트를 자동으로 찾는다.")]
    [SerializeField] private Transform player;

    [Header("Spawn")]
    [Tooltip("스폰 간격(초)")]
    [SerializeField] private float spawnInterval = 7f;   // 2 → 7초 (2026-11-18 「너무 끊임없이」) — 장 맵은 미리 배치라 옛 평지(Raid)에서만 쓴다

    [Tooltip("플레이어로부터의 스폰 거리")]
    [SerializeField] private float spawnRadius = 10f;

    [Tooltip("체크 시 정확히 spawnRadius 거리(원주)에만 스폰. 해제 시 원 내부에 분산 스폰.")]
    [SerializeField] private bool spawnOnRingOnly = true;

    [Header("Pooling")]
    [Tooltip("시작 시 미리 생성해둘 적 개수. 첫 스폰의 프레임 스파이크를 없앤다.")]
    [SerializeField] private int prewarmCount = 16;

    [Header("Archetypes")]
    [Tooltip("켜면 유형 9종 카탈로그에서 골라 낸다. 끄면 근접/원거리 둘만 나온다.")]
    [SerializeField] private bool useArchetypes = true;

    private GameManager gameManager;
    private PoolManager poolManager;
    private EnemyManager enemyManager;
    private float nextSpawnTime;

    /// <summary>유형 9종 프리팹. 비어 있으면 예전처럼 둘만 낸다.</summary>
    private EnemyPrefabCatalog catalog;

    /// <summary>이번 판의 조건. 무리 크기와 퍼짐이 여기서 온다.</summary>
    private RaidConditions Conditions => RaidManager.Current;

    private void Start()
    {
        gameManager = GameManager.Instance;
        poolManager = PoolManager.EnsureInstance();
        enemyManager = EnemyManager.EnsureInstance();

        if (player == null)
        {
            // 씬 참조를 수동으로 연결하지 않아도 동작하도록 자동 탐색한다.
            var playerMovement = FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Exclude);

            if (playerMovement != null)
            {
                player = playerMovement.transform;
                GameLogger.Log("[EnemySpawner] player 자동 연결");
            }
        }

        if (player != null)
        {
            enemyManager.SetPlayer(player);

            float tBerry = SceneFlow.SinceLoadMs;
            // 【임시】 열매 나무 2~3그루 — 산열매는 몬스터가 아니라 나무에서 딴다 (결정 2-76). 맵(9단계) 때 제자리로.
            BerryTree.SpawnForRaid(player.position);
            GameLogger.Log($"[LoadTime] 적 생성기 시작 {tBerry:0}ms · 열매 나무 {SceneFlow.SinceLoadMs - tBerry:0}ms");

            // 【임시】 철수 지점 2곳 — 25~35m · 원 안에서 5초 버티면 철수 (결정 2-78). 맵(9단계) 때 제자리로.
            if (!SceneFlow.InBunker)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                ExtractionDirector.SpawnForRaid(player.position);

                // 맵 상자 (결정 2-140) — 장독 · 궤 · 약단지 · 광주리. 판마다 새로 채운다.
                long tExtract = sw.ElapsedMilliseconds;
                LockedSite.SpawnForRaid(player.position);   // 잠긴 곳 먼저 — 상자 · 적이 그 안을 피한다 (결정 2-143)
                long tHouses = sw.ElapsedMilliseconds;
                LootBox.SpawnForRaid(player.position);
                GameLogger.Log($"[LoadTime] 철수 {tExtract}ms · 집 {tHouses - tExtract}ms · 상자 {sw.ElapsedMilliseconds - tHouses}ms · 씬 넘김부터 {SceneFlow.SinceLoadMs:0}ms");

                // 쓰러진 자리 (결정 2-93) — 이 장에 남아 있으면 이 판에 한 번 세운다.
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (ZoneMapTable.IsMapScene(scene))
                    FallenStash.SpawnForRaid(ZoneMapTable.ChapterOfScene(scene));
            }
        }

        if (enemyPrefab == null)
            GameLogger.Error("[EnemySpawner] enemyPrefab이 할당되지 않았습니다.", this);

        if (player == null)
            GameLogger.Error("[EnemySpawner] player 참조가 할당되지 않았습니다.", this);

        if (enemyPrefab != null)
            poolManager.Prewarm(enemyPrefab, prewarmCount);

        // 원거리 풀도 미리 데운다. 첫 원거리 적에서 프레임이 튀지 않게.
        if (rangedEnemyPrefab != null)
            poolManager.Prewarm(rangedEnemyPrefab, Mathf.Max(4, prewarmCount / 2));

        if (useArchetypes)
            LoadArchetypes();

        // 【미리 배치】 (결정 2-140) — 장 맵에서는 판이 열릴 때 이번 구역의 적을 전부 세워 두고, 더 낳지 않는다.
        if (!SceneFlow.InBunker && ZoneMap.Current != null && player != null)
        {
            var sw2 = System.Diagnostics.Stopwatch.StartNew();
            Populate();
            GameLogger.Log($"[LoadTime] 적 세우기 {sw2.ElapsedMilliseconds}ms · 씬 넘김부터 {SceneFlow.SinceLoadMs:0}ms");
        }
    }

    // ── 미리 배치 (결정 2-140) ─────────────────────────────────────────
    // 사용자 2026-11-18 「한 파밍에서 끊임없이 생성되는 게 아니라, 들어갔을 때 이미 마리 수가 정해져 등장해 있고
    // 그것들을 다 잡으면 끝」 — 덕코프도 맵이 열릴 때 정해진 자리 · 무리로 깔려 있고 다시 나오지 않는다.

    private bool populated;
    private readonly HashSet<EnemyController> population = new();
    private bool clearedAnnounced;

    /// <summary>이번 판에 미리 세운 적 중 아직 살아 있는 수.</summary>
    public int PopulationLeft => population.Count;

    private void Populate()
    {
        ChapterMap map = ZoneMap.Current.Map;
        // 이번 구역 — 모르면(에디터에서 씬을 바로 켠 경우 등) 플레이어가 선 구역.
        ZoneArea? area = map?.AreaOf(ZoneMap.Zone) ?? map?.AreaOf(map.ZoneAt(player.position));
        if (map == null || !area.HasValue)
            return;

        Rect r = area.Value.Bounds;
        int chapter = CurrentChapter();
        int target = PopulationTable.Count(chapter, ZoneWalkArea.Of(map, area.Value.ZoneId));   // 결정 2-163 — 네모가 아니라 걷는 땅 넓이
        var packs = new List<Vector3>();
        List<Vector3> extractions = ZoneMap.Anchors(MapAnchorKind.Extraction);
        var rng = new System.Random();
        int placed = 0, tries = 0;

        while (placed < target && tries++ < 800)
        {
            // 덕코프처럼 — 마을 · 야영지 둘레와 길가에 몰아서 (결정 2-150 · SpawnBias)
            var p = SpawnBias.Sample(map, area.Value.ZoneId, r, rng, SpawnBias.Mobs);
            p.y = player.position.y;
            if (Flat(p - player.position) < PopulationTable.MinFromStart || !ZoneMap.CanSpawnAt(p))
                continue;
            bool near = false;
            foreach (Vector3 e in extractions)
                near |= Flat(p - e) < PopulationTable.MinFromExtraction;
            foreach (Vector3 q in packs)
                near |= Flat(p - q) < PopulationTable.PackGap;
            if (near || !EnemyPathing.IsReachable(p, player.position, spawnPath ??= new UnityEngine.AI.NavMeshPath()))
                continue;

            packs.Add(p);
            GameObject firstPrefab = PickPrefab(out EnemyArchetype first);
            int count = catalog != null ? Mathf.Max(1, ZoneDataTable.PackSize(chapter, first, Random.value)) : 1;
            for (int i = 0; i < count && placed < target; i++)
            {
                Vector3 at = p + (i == 0 ? Vector3.zero : RandomFlat(Random.insideUnitCircle * GroupSpacing));
                GameObject body = poolManager.Spawn(i == 0 ? firstPrefab : PickPrefab(out _), at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                if (body == null || !body.TryGetComponent(out EnemyController enemy))
                    continue;
                enemy.KeepWhenFar = true;   // 멀어져도 풀로 돌려보내지 않는다 — 그 자리에 남아 있어야 한다
                population.Add(enemy);
                placed++;
            }
        }

        populated = true;
        EnemyController.Killed += OnPopulationKilled;
        GameLogger.Log($"[EnemySpawner] 미리 배치 — {placed}마리 · 무리 {packs.Count} (목표 {target})");
    }

    private void OnPopulationKilled(EnemyController enemy)
    {
        if (!population.Remove(enemy) || population.Count > 0 || clearedAnnounced)
            return;
        clearedAnnounced = true;
        StoryDialogueUI.ShowBanner("이 구역의 잡귀를 모두 쓰러뜨렸다 — 더는 나오지 않는다.", 3f);
    }

    private void OnDestroy() => EnemyController.Killed -= OnPopulationKilled;

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    /// <summary>
    /// 유형 9종을 불러 온다. 카탈로그가 없거나 비었으면 예전처럼 둘만 낸다 —
    /// 카탈로그를 안 만들었다고 적이 하나도 안 나오면 안 된다.
    /// </summary>
    private void LoadArchetypes()
    {
        catalog = EnemyPrefabCatalog.Load();

        if (catalog == null || catalog.FilledCount == 0)
        {
            GameLogger.Warning("[EnemySpawner] 유형 카탈로그가 없습니다. "
                               + "「Dokkaebi/Enemy/유형 프리팹 카탈로그 생성」을 실행하십시오. "
                               + "지금은 근접·원거리 둘만 나옵니다.");

            catalog = null;
            return;
        }

        // 조건을 여기서 한 번 굴려 둔다. 첫 적이 스폰될 때 굴리면
        // 그 프레임에 로그와 계산이 몰린다.
        RaidManager.EnsureInstance();

        // 유형마다 풀을 조금씩 데운다. 아홉 종을 prewarmCount씩 데우면
        // 시작할 때 프레임이 통째로 날아간다.
        int each = Mathf.Max(2, prewarmCount / EnemyArchetypeTable.Count);

        for (int i = 0; i < EnemyArchetypeTable.Count; i++)
        {
            GameObject prefab = catalog.Get((EnemyArchetype)i);

            if (prefab != null)
                poolManager.Prewarm(prefab, each);
        }
    }

    private void Update()
    {
        if (gameManager == null || !gameManager.IsPlaying)
            return;

        if (enemyPrefab == null || player == null)
            return;

        // 미리 배치한 판은 더 낳지 않는다 (결정 2-140).
        if (populated)
            return;

        if (Time.time < nextSpawnTime)
            return;

        // 동시 생존 수 상한을 넘으면 스폰을 건너뛴다. 모바일 프레임 방어선이다.
        if (!enemyManager.CanSpawn)
        {
            nextSpawnTime = Time.time + spawnInterval;
            return;
        }

        SpawnEnemy();

        nextSpawnTime = Time.time + spawnInterval;
    }

    /// <summary>
    /// 이번에 무엇을 낼지 고른다.
    ///
    /// 섞는 이유 — 근접만 나오면 플레이어가 배우는 것은 「거리 유지」 하나뿐이다.
    /// 원거리가 섞여야 「어느 쪽을 먼저 처리할까」가 생기고, 대시가
    /// 회피 기술로도 접근 기술로도 쓰인다. (Combat_Baseline 5절)
    /// </summary>
    /// <summary>이번 구역이 속한 장. 모르면 0장.</summary>
    private static int CurrentChapter()
    {
        ChapterData c = ZoneDataTable.ChapterOfZone(StoryManager.TargetZone);
        return c != null ? c.Chapter : 0;
    }

    private GameObject PickPrefab(out EnemyArchetype archetype)
    {
        archetype = EnemyArchetype.Scav;

        // 카탈로그가 있으면 이번 구역이 속한 장의 일반 적 풀에서 고른다 (Zone Data · 결정 2-57).
        // 예전에는 9종에서 고르게 뽑았다 — 1장에 무주귀가 나왔다.
        if (catalog != null)
        {
            // 달 · 날씨가 비중을 바꾼다 — 삭 무주귀 · 보름 물가 수귀 · 독안개 왕지네 (결정 2-62 · 2-64).
            RaidConditions conditions = Conditions;
            bool waterside = ZoneDataTable.IsWaterside(StoryManager.TargetZone);
            archetype = ZoneDataTable.Pick(CurrentChapter(), Random.value, a => conditions.SpawnWeight(a, waterside));

            GameObject picked = catalog.Get(archetype);

            if (picked != null)
                return picked;
        }

        if (rangedEnemyPrefab == null || rangedRatio <= 0f)
            return enemyPrefab;

        return Random.value < rangedRatio ? rangedEnemyPrefab : enemyPrefab;
    }

    /// <summary>
    /// 한 번에 몇을 낼지. 【밀집·산개 특성이 여기서 보인다.】
    ///
    /// 표의 배율이 1.6이면 「가끔 둘이 같이 나온다」로 읽힌다 —
    /// 1.6을 그대로 반올림하면 늘 둘이라 「밀집」이 상시가 되어 버린다.
    /// 소수부를 확률로 쓴다.
    /// </summary>
    private int RollGroupSize()
    {
        float scale = Mathf.Max(0.1f, Conditions.GroupSizeScale);

        int whole = Mathf.FloorToInt(scale);

        if (Random.value < scale - whole)
            whole++;

        return Mathf.Max(1, whole);
    }

    private void SpawnEnemy()
    {
        // 무리 크기 = 장의 무리 크기(Zone Data · 결정 2-69) × 이번 판 조건의 배율(밀집 · 산개).
        // 첫 마리를 먼저 골라야 4장 잡귀 떼를 안다.
        GameObject firstPrefab = PickPrefab(out EnemyArchetype first);
        int count = catalog != null
            ? Mathf.Max(1, Mathf.RoundToInt(ZoneDataTable.PackSize(CurrentChapter(), first, Random.value)
                                             * Mathf.Max(0.1f, Conditions.GroupSizeScale)))
            : RollGroupSize();

        // 퍼짐 배율 — 산개는 넓게, 밀집은 좁게 나온다.
        float spread = spawnRadius * Mathf.Max(0.1f, Conditions.SpreadScale);

        Vector3 origin = PickSpawnPoint(spread);

        for (int i = 0; i < count; i++)
        {
            if (!enemyManager.CanSpawn)
                return;

            // 무리는 한 자리에 겹쳐 나오지 않는다. 첫 마리 주변에 흩는다.
            Vector3 offset = i == 0
                ? Vector3.zero
                : RandomFlat(Random.insideUnitCircle * GroupSpacing);

            poolManager.Spawn(i == 0 ? firstPrefab : PickPrefab(out _), origin + offset, Quaternion.identity);
        }
    }

    /// <summary>무리가 흩어지는 반경(m). 겹쳐 나오면 한 마리처럼 보인다.</summary>
    private const float GroupSpacing = 2.5f;

    /// <summary>처음 쓸 때 만든다 — 필드 초기화 중에는 NavMeshPath를 만들 수 없다.</summary>
    private UnityEngine.AI.NavMeshPath spawnPath;

    /// <summary>
    /// 낳을 자리. 장 맵에서는 덩어리 안 · 닫힌 구역(금줄 너머) · 바닥 밖에 나오지 않게 몇 번 다시 고른다 (결정 2-86).
    /// 걸어서 플레이어에게 닿는 자리만 쓰고(덩어리 안쪽에 갇힌 칸 · 지붕 위 제외), 되도록 덩어리 뒤
    /// (플레이어 눈에 안 보이는 곳)를 고른다 (결정 2-89). NavMesh가 없는 씬은 예전 그대로.
    /// </summary>
    private Vector3 PickSpawnPoint(float radius)
    {
        Vector3 candidate = player.position;
        Vector3? reachable = null;
        Vector3 eye = player.position + Vector3.up;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            Vector2 circle = Random.insideUnitCircle;

            if (spawnOnRingOnly)
                circle = circle.normalized;

            candidate = player.position + RandomFlat(circle * radius);

            if (!ZoneMap.CanSpawnAt(candidate) || !EnemyPathing.IsReachable(candidate, player.position, spawnPath ??= new UnityEngine.AI.NavMeshPath()))
                continue;

            bool hidden = Physics.Linecast(eye, candidate + Vector3.up, GameLayers.ShotBlockMask,
                QueryTriggerInteraction.Ignore);

            if (hidden)
                return candidate;

            reachable ??= candidate;
        }

        return reachable ?? candidate;
    }

    private static Vector3 RandomFlat(Vector2 circle)
    {
        return new Vector3(circle.x, 0f, circle.y);
    }
}
