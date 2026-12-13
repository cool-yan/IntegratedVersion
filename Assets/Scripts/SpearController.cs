using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class SpearController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("References")]
    public Animator spearAnimator;
    public float attackCooldown = 0.6f;
    public string attackTriggerName = "SpearAttack";

    [Header("Input")]
    private InputAction attackAction;

    [Header("Audio Input")]
    public AudioSource audioSource;

    public event Action OnAttackStarted;


    public AudioClip attackSound;
    private bool isAttacking = false;

    public bool IsBusy => isAttacking;

    void Awake()
    {
        if (spearAnimator == null)
        {
            spearAnimator = GetComponent<Animator>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }
    void Start()
    {

    }

    void OnEnable()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
        attackAction.Enable();
        attackAction.performed += OnAttackPerformed;
        
        Debug.Log("Attack enabled");
    }

    void OnDisable()
    { 
        attackAction.performed -= OnAttackPerformed;
        attackAction.Disable();
    }

    private void Update()
    {
        if(attackAction == null)
        {
            tryAttack();
        }
    }
    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        Debug.Log("Attacked");
        tryAttack();
        
    }

    private void tryAttack()
    {
        if (isAttacking) return;
        StartCoroutine(PerformSpearAttack());
    }

    private IEnumerator PerformSpearAttack()
    {
        isAttacking = true;
        if(spearAnimator != null)
        {
            spearAnimator.ResetTrigger(attackTriggerName);
            spearAnimator.SetTrigger(attackTriggerName);
        }

        if(audioSource != null && attackSound != null)
        {
            audioSource.PlayOneShot(attackSound);
        }

        OnAttackStarted?.Invoke();

        yield return new WaitForSeconds(attackCooldown);

        isAttacking = false;
    }
}
