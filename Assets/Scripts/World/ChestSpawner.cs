using System.Collections.Generic;
using UnityEngine;

public class ChestSpawner : MonoBehaviour
{
    [Header("Настройки генерации")]
    [SerializeField] private ChestInteractable chestPrefab;
    [SerializeField, Min(1)] private int chestCount = 12;
    [SerializeField] private Vector3 areaCenter = Vector3.zero;
    [SerializeField] private Vector2 areaSize = new Vector2(28f, 28f);
    [SerializeField, Min(1f)] private float minDistanceBetweenChests = 3.2f;
    [SerializeField, Min(2f)] private float minDistanceFromCenter = 5.5f;

    [Header("Предметы (ScriptableObject)")]
    [SerializeField] private ItemData cabbageItem;
    [SerializeField] private ItemData repairItem;
    [SerializeField] private MerchantCart merchantCart;

    private readonly List<Vector3> spawnedPositions = new List<Vector3>();

    private void Start()
    {
        SpawnChests();
    }

    public void SpawnChests()
    {
        if (chestPrefab == null || cabbageItem == null || repairItem == null)
        {
            Debug.LogError("ChestSpawner: не назначены chestPrefab, cabbageItem или repairItem!");
            return;
        }

        spawnedPositions.Clear();

        int targetCabbage = merchantCart != null ? merchantCart.TargetCabbage : 5;
        int cabbagePerChest = Mathf.Max(1, cabbageItem.Value);
        int minCabbageChests = Mathf.CeilToInt((float)targetCabbage / cabbagePerChest);

        int actualChestCount = chestCount;
        if (actualChestCount < minCabbageChests)
        {
            Debug.LogWarning($"ChestSpawner: chestCount ({chestCount}) меньше необходимого ({minCabbageChests}). Увеличено автоматически для проходимости.");
            actualChestCount = minCabbageChests;
        }

        List<ItemData> lootPool = new List<ItemData>(actualChestCount);
        for (int i = 0; i < minCabbageChests; i++)
        {
            lootPool.Add(cabbageItem);
        }

        int remaining = actualChestCount - minCabbageChests;
        for (int i = 0; i < remaining; i++)
        {
            bool addExtraCabbage = (i == 0 && remaining >= 3) || (i > 1 && Random.value < 0.3f);
            lootPool.Add(addExtraCabbage ? cabbageItem : repairItem);
        }

        for (int i = lootPool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (lootPool[i], lootPool[j]) = (lootPool[j], lootPool[i]);
        }

        for (int i = 0; i < lootPool.Count; i++)
        {
            Vector3 pos = FindValidSpawnPosition();
            spawnedPositions.Add(pos);

            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            ChestInteractable chest = Instantiate(chestPrefab, pos, rot, transform);
            chest.name = $"Chest_{i + 1:00}";
            chest.Initialize(lootPool[i]);
        }
    }

    private Vector3 FindValidSpawnPosition()
    {
        Vector3 fallback = areaCenter + new Vector3(minDistanceFromCenter, 0f, 0f);
        float halfX = areaSize.x * 0.5f;
        float halfZ = areaSize.y * 0.5f;

        for (int attempt = 0; attempt < 50; attempt++)
        {
            float x = areaCenter.x + Random.Range(-halfX, halfX);
            float z = areaCenter.z + Random.Range(-halfZ, halfZ);
            Vector3 candidate = new Vector3(x, areaCenter.y, z);

            if (Vector3.Distance(candidate, areaCenter) < minDistanceFromCenter)
                continue;

            bool tooClose = false;
            for (int i = 0; i < spawnedPositions.Count; i++)
            {
                if (Vector3.Distance(candidate, spawnedPositions[i]) < minDistanceBetweenChests)
                {
                    tooClose = true;
                    break;
                }
            }

            if (!tooClose)
                return candidate;

            fallback = candidate;
        }

        return fallback;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.35f);
        Gizmos.DrawWireCube(areaCenter, new Vector3(areaSize.x, 0.5f, areaSize.y));
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(areaCenter, minDistanceFromCenter);
    }
}