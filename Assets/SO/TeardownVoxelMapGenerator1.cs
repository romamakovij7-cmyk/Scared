using System.Collections.Generic;
using UnityEngine;

public class AdvancedSpawner : MonoBehaviour
{
    [Header("Префаб")]
    public GameObject prefabToSpawn;

    [Header("Обмеження")]
    public int maxObjects = 15;
    public float minDistanceBetween = 2f;
    public float maxDistance = 100f;
    public LayerMask spawnableLayers;

    [Header("Попередній перегляд")]
    public GameObject previewObject;

    private readonly List<Vector3> spawnedPositions = new List<Vector3>();

    void Update()
    {
        HandlePreview();

        if (Input.GetMouseButtonDown(0))
        {
            TrySpawn();
        }
    }

    void HandlePreview()
    {
        if (previewObject == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance, spawnableLayers))
        {
            previewObject.SetActive(true);
            previewObject.transform.position = hit.point + hit.normal * 0.1f;
            previewObject.transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
        }
        else
        {
            previewObject.SetActive(false);
        }
    }

    void TrySpawn()
    {
        if (spawnedPositions.Count >= maxObjects)
        {
            Debug.Log("Досягнуто максимум об'єктів: " + maxObjects);
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance, spawnableLayers))
        {
            if (IsTooClose(hit.point))
            {
                Debug.Log("Занадто близько до іншого об'єкта!");
                return;
            }

            Vector3 pos = hit.point + hit.normal * 0.1f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, hit.normal);

            Instantiate(prefabToSpawn, pos, rot);
            spawnedPositions.Add(hit.point);

            Debug.Log($"Заспавнено {spawnedPositions.Count}/{maxObjects}");
        }
    }

    bool IsTooClose(Vector3 newPosition)
    {
        foreach (Vector3 existingPos in spawnedPositions)
        {
            if (Vector3.Distance(newPosition, existingPos) < minDistanceBetween)
            {
                return true;
            }
        }
        return false;
    }
}