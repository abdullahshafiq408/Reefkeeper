using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// OBJECT POOL pattern. Reuses inactive GameObjects (creatures, algae patches, bubbles,
/// death effects) instead of Instantiate/Destroy, which avoids lag spikes.
/// </summary>
public class ObjectPool : MonoBehaviour
{
    readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    readonly Dictionary<GameObject, GameObject> templateOf = new Dictionary<GameObject, GameObject>();

    public int CreatedCount { get; private set; }

    public GameObject Get(GameObject template, Vector3 position)
    {
        if (!pools.TryGetValue(template, out var queue))
        {
            queue = new Queue<GameObject>();
            pools[template] = queue;
        }

        GameObject obj = null;
        while (queue.Count > 0 && obj == null) obj = queue.Dequeue();
        if (obj == null) obj = CreateNew(template);

        obj.transform.position = position;
        obj.SetActive(true);
        return obj;
    }

    public void Return(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return;
        if (!templateOf.TryGetValue(obj, out var template)) { Destroy(obj); return; }
        obj.SetActive(false);
        pools[template].Enqueue(obj);
    }

    GameObject CreateNew(GameObject template)
    {
        var obj = Instantiate(template, transform);   // template is inactive, so the copy starts inactive
        obj.name = template.name;
        templateOf[obj] = template;
        CreatedCount++;
        return obj;
    }
}
