# Unity Object Pooling System

A lightweight, tag-indexed **Object Pooling** module for Unity designed to minimize runtime instantiation overhead and Garbage Collection (GC) spikes.

## Features

- **Tag-Based Lookup:** Fast $O(1)$ retrieval using a dictionary of queues.
- **Optional Dynamic Expansion:** Configure per-pool whether it can instantiate new objects when empty or strictly enforce its initial capacity.
- **Lifecycle Callbacks:** Clean `IPooledObject` interface (`OnObjectSpawn` / `OnObjectReturn`) to reset physics, coroutines, or visual effects.
- **Self-Returning Support:** Optional `IPoolTaggable` interface lets pooled objects remember their own tag without hardcoding strings.
- **Double-Return Protection:** Safely ignores redundant `ReturnToPool` calls on already inactive objects.

## Files Included

| File | Description |
| :--- | :--- |
| `ObjectPooler.cs` | Core singleton manager that pre-instantiates, spawns, and recycles pooled `GameObject` instances. |
| `IPooledObject.cs` | Interface for components that need spawn and return lifecycle hooks. |
| `IPoolTaggable.cs` | Interface for components that store their assigned pool tag to return themselves. |

## Setup

1. Copy the `ObjectPooling` folder into your Unity project's `Assets/Scripts/` directory.
2. Create an empty `GameObject` in your scene (e.g., `ObjectPooler`) and attach the `ObjectPooler` component.
3. In the Inspector, add entries to the **Pools** list:
   - **Tag:** Unique string identifier (e.g., `"Bullet"`).
   - **Prefab:** The `GameObject` prefab to pool.
   - **Initial Size:** Number of instances pre-instantiated on `Awake`.
   - **Allow Expansion:** Check to allow the pool to grow dynamically if all instances are in use.

## Usage Examples

### 1. Spawning an Object

```csharp
using Core.ObjectPooling;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private string bulletPoolTag = "Bullet";

    public void Fire()
    {
        // Spawn at a specific position and rotation
        ObjectPooler.Instance.SpawnFromPool(bulletPoolTag, firePoint.position, firePoint.rotation);

        // Or spawn using a reference Transform (optionally parenting it)
        // ObjectPooler.Instance.SpawnFromPool(bulletPoolTag, firePoint, setAsParent: false);
    }
}
```

### 2. Implementing Lifecycle Callbacks & Self-Returning

Attach a script implementing `IPooledObject` and `IPoolTaggable` to your pooled prefab so it can reset its state and return itself to the pool:

```csharp
using Core.ObjectPooling;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PooledProjectile : MonoBehaviour, IPooledObject, IPoolTaggable
{
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifeTime = 3f;

    private Rigidbody _rb;
    private string _poolTag;
    private float _timer;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void SetPoolTag(string poolTag)
    {
        _poolTag = poolTag;
    }

    public void OnObjectSpawn()
    {
        _timer = lifeTime;
        _rb.linearVelocity = transform.forward * speed;
    }

    public void OnObjectReturn()
    {
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
    }

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            ObjectPooler.Instance.ReturnToPool(_poolTag, gameObject);
        }
    }
}
```

## Notes

- Pools are initialized in `Awake()`, ensuring they are ready before other scripts execute `Start()`.
- If you are using Unity 2022.3 LTS or earlier, replace `_rb.linearVelocity` with `_rb.velocity` in the example above.