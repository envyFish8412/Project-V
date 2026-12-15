using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerThrow : MonoBehaviour
{
    [Header("References")]
    public Transform throwPoint;
    public GameObject propPrefab;
    
    public float throwSpeed = 15f;
    public float upwardSpeed = 3f;

    private void Awake()
    {
        if (throwPoint == null)
        {
            throwPoint = transform.Find("Main Camera/ThrowPoint");
        }

        if (throwPoint == null)
        {
            Debug.LogError("ThrowPoint not found!");
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            Debug.Log("G key pressed!");
            SpawnProp();
        }
    }

   private void SpawnProp()
{
    if (propPrefab == null || throwPoint == null)
        return;

    GameObject obj = Instantiate(
        propPrefab,
        throwPoint.position,
        throwPoint.rotation
    );

    Granade grenade = obj.GetComponent<Granade>();

    if (grenade != null)
    {
        grenade.SetOwner(gameObject);
    }

    Rigidbody rb = obj.GetComponent<Rigidbody>();

    if (rb != null)
    {
        rb.linearVelocity =
            throwPoint.forward * throwSpeed +
            Vector3.up * upwardSpeed;
    }
}
}