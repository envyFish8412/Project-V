using UnityEngine;
using UnityEngine.InputSystem;
using Unity.FPS.Game;

public class MedkitPickup : MonoBehaviour
{
    [Header("Health Settings")]
    public float healAmount = 25f;

    [Header("Animation")]
    public float rotationSpeed = 60f;
    public float floatHeight = 0.15f;
    public float floatSpeed = 2f;

    private Vector3 startPosition;
    private Health playerHealth;
    private bool collected;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        // Rotate
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);

        // Float up and down
        transform.position = startPosition +
            Vector3.up * Mathf.Sin(Time.time * floatSpeed) * floatHeight;

        // Press E to collect
        if (playerHealth != null &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            CollectMedkit();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Health health = other.GetComponentInParent<Health>();

        if (health != null && health.CompareTag("Player"))
        {
            playerHealth = health;
            Debug.Log("Press E to pick up Medkit");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<Health>() == playerHealth)
        {
            playerHealth = null;
        }
    }

    private void CollectMedkit()
    {
        if (collected || playerHealth.CurrentHealth <= 0f)
            return;

        if (!playerHealth.CanPickup())
        {
            Debug.Log("Health is already full!");
            return;
        }

        collected = true;

        playerHealth.Heal(healAmount);

        Debug.Log("Medkit collected! HP: " + playerHealth.CurrentHealth);

        Destroy(gameObject);
    }
}