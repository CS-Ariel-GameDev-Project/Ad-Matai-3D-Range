using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

// Procedurally generates random cover barricades on the range and rebuilds the NavMesh.
public class RangeLevelGenerator : MonoBehaviour
{
    [Header("NavMesh Reference")]
    [SerializeField] private NavMeshSurface navMeshSurface;

    [Header("Cover Prefabs")]
    [SerializeField] private GameObject[] barricadePrefabs;
    [SerializeField] private int minBarricades = 6;
    [SerializeField] private int maxBarricades = 12;

    [Header("Range Generation Bounds")]
    [SerializeField] private Vector3 areaCenter = new Vector3(0f, 0f, 22f);
    [SerializeField] private Vector3 areaSize = new Vector3(36f, 1f, 30f);
    [SerializeField] private float minSpacingBetweenBarricades = 4.5f;

    private readonly List<Vector3> spawnedPositions = new List<Vector3>();

    private void Awake()
    {
        GenerateRandomRangeLayout();
    }

    public void GenerateRandomRangeLayout()
    {
        if (barricadePrefabs == null || barricadePrefabs.Length == 0)
        {
            Debug.LogWarning("RangeLevelGenerator: Assign at least one barricade prefab.");
            return;
        }

        int count = Random.Range(minBarricades, maxBarricades + 1);
        float halfX = areaSize.x * 0.5f;
        float halfZ = areaSize.z * 0.5f;

        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float x = Random.Range(areaCenter.x - halfX, areaCenter.x + halfX);
                float z = Random.Range(areaCenter.z - halfZ, areaCenter.z + halfZ);
                Vector3 candidate = new Vector3(x, 0f, z);

                bool tooClose = false;
                foreach (Vector3 existing in spawnedPositions)
                {
                    if (Vector3.Distance(candidate, existing) < minSpacingBetweenBarricades)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    GameObject prefab = barricadePrefabs[Random.Range(0, barricadePrefabs.Length)];
                    Quaternion randomYaw = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);
                    Instantiate(prefab, candidate, randomYaw, transform);
                    spawnedPositions.Add(candidate);
                    break;
                }
            }
        }

        // Rebuild the NavMesh at runtime so NavMeshAgents pathfind around the random cover.
        if (navMeshSurface != null)
        {
            navMeshSurface.BuildNavMesh();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(areaCenter, areaSize);
    }
}