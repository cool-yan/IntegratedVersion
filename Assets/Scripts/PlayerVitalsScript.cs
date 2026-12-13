using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerVitalsScript : MonoBehaviour
{

    public Slider HealthBar;
    public Slider StaminaBar;
    public Slider OxygenBar;

    //health settings
    public float maxHealth = 100;
    public float currentHealth = 100;
    public float drownDPS = 10f; // damage per second
    public float healthRegenSpeed = 5f; // health regained per second when not taking damage
    public float healthRegenDelay = 5f; // delay before health starts regenerating after taking damage
    private float healthRegenTimer = 0f; // timer to track time since last damage taken


    //Stamina settings
    public float maxStamina = 100f;
    public float currentStamina = 100f;
    public float staminaDrainRate = 20f;
    public float staminaRegenRate = 15f;

    //Oxygen settings
    public Transform playerHead; // Main Camera 
    public Transform waterSurface; // Water plane
    public float maxOxygen = 100f;
    public float currentOxygen = 100f;
    public float oxygenDrainRate = 12f;
    public float oxygenRegenRate = 25f;

    public UnityEvent onPlayerDie;
    
    public bool canSprint = true;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        currentOxygen = maxOxygen;
        UpdateUI();
    }

    // Update is called once per frame
    void Update()
    {
        HandleStamina();
        HandleOxygen();
        UpdateUI();
        RegainHealth();
    }

    void HandleStamina()
    {
        if (Keyboard.current == null) return;

        bool isPressingShift = Keyboard.current.leftShiftKey.isPressed;
        bool isMoving = Keyboard.current.wKey.isPressed ||
                        Keyboard.current.aKey.isPressed ||
                        Keyboard.current.sKey.isPressed ||
                        Keyboard.current.dKey.isPressed;

        if (isPressingShift && isMoving && currentStamina > 0f && canSprint)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                canSprint = false; // Prevent sprinting until stamina recovers slightly
            }
        }
        else
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            if (currentStamina >= maxStamina)
                currentStamina = maxStamina;

            // Allow sprinting again once stamina reaches 20%
            if (currentStamina >= maxStamina * 0.2f)
                canSprint = true;
        }
    }

    void HandleOxygen()
    {
        if (playerHead == null || waterSurface == null) return;

        // Check if the player's camera/head is below the water surface Y level
        bool isFullySubmerged = playerHead.position.y < waterSurface.position.y;

        if (isFullySubmerged)
        {
            currentOxygen -= oxygenDrainRate * Time.deltaTime;
            if (currentOxygen <= 0f)
            {
                currentOxygen = 0f;
                TakeDamage(drownDPS * Time.deltaTime);
            }
        }
        else
        {
            // Surfaced: restore oxygen back to normal
            currentOxygen += oxygenRegenRate * Time.deltaTime;
            if (currentOxygen > maxOxygen)
                currentOxygen = maxOxygen;
        }
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        healthRegenTimer = healthRegenDelay;

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            onPlayerDie?.Invoke();
            Debug.Log("Player died");
        }
    }

    void UpdateUI()
    {
        if (HealthBar != null) HealthBar.value = currentHealth;
        if (StaminaBar != null) StaminaBar.value = currentStamina;
        if (OxygenBar != null) OxygenBar.value = currentOxygen;
    }

    void RegainHealth()
    {
        if(healthRegenTimer > 0f)
        {
            healthRegenTimer -= Time.deltaTime;
            return;
        }

        if (currentHealth > 0f && currentHealth < maxHealth && currentOxygen >= maxOxygen)
        {
            currentHealth += healthRegenSpeed * Time.deltaTime; // Regain 5 health per second
            if (currentHealth > maxHealth)
                currentHealth = maxHealth;
        }
    }
}
