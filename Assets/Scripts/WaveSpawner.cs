using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Creates 3D target waves on the NavMesh and clears the range when the round ends.
public class WaveSpawner : MonoBehaviour
{
    private const int DEFAULT_TOTAL_WAVES = 1000;
    private const int DEFAULT_MIN_TARGETS_PER_WAVE = 2;
    private const int DEFAULT_MAX_TARGETS_PER_WAVE = 4;
    private const float DEFAULT_GREEN_PENALTY_CHANCE = 0.33f;
    private const float DEFAULT_DELAY_BETWEEN_WAVES = 1.0f;
    private const int DEFAULT_TARGET_SCORE_TO_PASS = 350;

    private const float DEFAULT_MIN_SPAWN_DISTANCE = 2.0f;
    private const int DEFAULT_MAX_SPAWN_ATTEMPTS = 50;
    private const float HALF_DIVISOR = 2f;
    private const int EXCLUSIVE_RANGE_OFFSET = 1;

    [Header("Prefabs")]
    [SerializeField] private GameObject redTargetPrefab;
    [SerializeField] private GameObject greenTargetPrefab;

    [Header("LiveOps Remote Config")]
    [SerializeField] private RangeRemoteConfig remoteConfig;

    [Header("Procedural Wave Settings")]
    [SerializeField] private int totalWaves = DEFAULT_TOTAL_WAVES;
    [SerializeField] private int minTargetsPerWave = DEFAULT_MIN_TARGETS_PER_WAVE;
    [SerializeField] private int maxTargetsPerWave = DEFAULT_MAX_TARGETS_PER_WAVE;
    [SerializeField] private float greenPenaltyChance = DEFAULT_GREEN_PENALTY_CHANCE;
    [SerializeField] private float delayBetweenWaves = DEFAULT_DELAY_BETWEEN_WAVES;

    [Header("Pass Condition")]
    [SerializeField] private int targetScoreToPass = DEFAULT_TARGET_SCORE_TO_PASS;
    public int TargetScoreToPass => targetScoreToPass;

    [Header("3D Spawn Bounds (XZ Range Floor)")]
    [SerializeField] private Vector3 spawnCenter = new Vector3(0f, 0f, 24f);
    [SerializeField] private Vector3 spawnAreaSize = new Vector3(34f, 1f, 28f);

    [Header("Overlap Prevention")]
    [SerializeField] private float minSpawnDistance = DEFAULT_MIN_SPAWN_DISTANCE;
    [SerializeField] private int maxSpawnAttempts = DEFAULT_MAX_SPAWN_ATTEMPTS;
    [SerializeField] private LayerMask obstacleLayers;

    private bool isSpawning = true;
    private readonly List<GameObject> activeRedTargets = new List<GameObject>();

    private void OnEnable()
    {
        ShootingRangeTimer.OnTimerExpired += StopSpawning;
    }

    private void OnDisable()
    {
        ShootingRangeTimer.OnTimerExpired -= StopSpawning;
    }

    private IEnumerator Start()
    {
        if (remoteConfig != null && remoteConfig.isActiveAndEnabled)
        {
            yield return new WaitUntil(() => remoteConfig.IsReady);
            ApplyRemoteConfig();
        }

        if (isSpawning)
        {
            StartCoroutine(SpawnWavesRoutine());
        }
    }

    private void ApplyRemoteConfig()
    {
        if (remoteConfig == null) return;

        minTargetsPerWave = remoteConfig.MinWaveSize;
        maxTargetsPerWave = remoteConfig.MaxWaveSize;
        greenPenaltyChance = remoteConfig.GreenTargetChance;
    }

    public void StopSpawning()
    {
        isSpawning = false;
        StopAllCoroutines();

        Target[] remainingTargets = FindObjectsByType<Target>(FindObjectsSortMode.None);
        foreach (Target target in remainingTargets)
        {
            if (target.TryGetComponent<Collider>(out var col))
            {
                col.enabled = false;
            }
            Destroy(target.gameObject);
        }
    }

    private IEnumerator SpawnWavesRoutine()
    {
        for (int wave = 0; wave < totalWaves && isSpawning; wave++)
        {
            activeRedTargets.Clear();
            int targetCount = Random.Range(minTargetsPerWave, maxTargetsPerWave + EXCLUSIVE_RANGE_OFFSET);

            for (int i = 0; i < targetCount; i++)
            {
                SpawnTarget();
            }

            yield return new WaitUntil(() => AllRedTargetsCleared());
            ClearRemainingGreenTargets();
            yield return new WaitForSeconds(delayBetweenWaves);
        }
    }

    private bool AllRedTargetsCleared()
    {
        activeRedTargets.RemoveAll(t => t == null);
        return activeRedTargets.Count == 0;
    }

    private void ClearRemainingGreenTargets()
    {
        Target[] allTargets = FindObjectsByType<Target>(FindObjectsSortMode.None);
        foreach (Target target in allTargets)
        {
            if (target != null && target.IsPenaltyTarget)
            {
                Destroy(target.gameObject);
            }
        }
    }

    private void SpawnTarget()
    {
        bool isGreen = Random.value < greenPenaltyChance;
        GameObject prefabToSpawn = isGreen ? greenTargetPrefab : redTargetPrefab;
        if (prefabToSpawn == null) return;

        Vector3 spawnPosition = GetValidSpawnPosition();
        GameObject spawned = Instantiate(prefabToSpawn, spawnPosition, Quaternion.Euler(0f, 180f, 0f));

        if (!isGreen)
        {
            activeRedTargets.Add(spawned);
        }
    }

    // Finds a valid NavMesh point clear of barricades and other targets.
    private Vector3 GetValidSpawnPosition()
    {
        float halfWidth = spawnAreaSize.x / HALF_DIVISOR;
        float halfDepth = spawnAreaSize.z / HALF_DIVISOR;

        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            float randomX = Random.Range(spawnCenter.x - halfWidth, spawnCenter.x + halfWidth);
            float randomZ = Random.Range(spawnCenter.z - halfDepth, spawnCenter.z + halfDepth);
            Vector3 candidate = new Vector3(randomX, spawnCenter.y, randomZ);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 2.0f, NavMesh.AllAreas))
            {
                Vector3 checkCenter = navHit.position + Vector3.up * 1f;
                if (!Physics.CheckSphere(checkCenter, minSpawnDistance, obstacleLayers))
                {
                    return navHit.position;
                }
            }
        }

        return spawnCenter;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(spawnCenter, spawnAreaSize);
    }
}