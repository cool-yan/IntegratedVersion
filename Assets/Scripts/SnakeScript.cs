using System.Collections;
using UnityEngine;

public class SnakeScript : MonoBehaviour
{
    public SnakeBehavior snakeType;
    Animator animator;
    public bool hearPlayer;
    public bool hitOtherObject = false;
    public float currentSpeed = 0f;
    public float maxSpeed = 1f;
    public float acceleration = 0.5f;
    public float turnSpeed = 180f;
    private bool isAttack;
    public float stopDistance = 3f;
    delegate void SnakeState();
    SnakeState snakeState;

    [SerializeField] GameObject player;
    [SerializeField] Transform playerPosition;
    [SerializeField] AudioClip snakeSound;
    [SerializeField] AudioSource audioSource;
    private bool soundCoolDown;
    private Vector3 direction;

    private Quaternion targetRotation;
    [SerializeField] BoxCollider attackRange;
    float changeAngle = -90;
    void Awake() 
    {
        player = GameObject.FindGameObjectWithTag("Player");
        animator = gameObject.GetComponent<Animator>();
        hearPlayer = animator.GetBool("HearPlayer");
    }
    void Start()
    {
        playerPosition = player.transform;
        snakeState += PlaySound;


        if (snakeType == SnakeBehavior.Aggressive)
        {
            snakeState += Aggresive;
            attackRange.center = new Vector3(0, 0.08f, 0);
            attackRange.size = new Vector3(0.3f, 0.36f, 0.4f);
        }
        else if (snakeType == SnakeBehavior.Defensive)
        {
            snakeState += Defensive;
            attackRange.center = new Vector3(0, 0.15f, 0);
            attackRange.size = new Vector3(0.6f, 0.4f, 0.4f);
        }
        else
        {
            Debug.Log("No Behavior");
        }
    }

    public void HearPlayer(bool hear)
    {
        hearPlayer = hear;
        if (hear)
        {
            animator.SetBool("HearPlayer", true);
        }
        else if (!hear)
        {
            animator.SetBool("HearPlayer", false);
        }
    }

    void Defensive()
    {
        if (hearPlayer)
        {
            animator.SetBool("Defensive", true);
        }
        else
        {
            animator.SetBool("Defensive", false);
        }
    }
    void Aggresive()
    {
        if (hearPlayer)
        {
            direction = player.transform.position - transform.position;
            direction.y = 0f;

            if (isAttack || direction.magnitude <= stopDistance)
            {
                currentSpeed = 0f;
                animator.SetBool("Move", false);
                animator.SetFloat("Movement", currentSpeed);
                return;
            }

            Vector3 moveDirection = direction.normalized;

            if (hitOtherObject)
            {
                Debug.Log("Got Change");
                moveDirection = Quaternion.Euler(0f, changeAngle, 0f) * moveDirection;
            }
            animator.SetBool("Move", true);

            currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, acceleration * Time.deltaTime);
            animator.SetFloat("Movement", currentSpeed);

            targetRotation = Quaternion.LookRotation(moveDirection) * Quaternion.Euler(0f, 90f, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);

            transform.position += moveDirection  * currentSpeed * Time.deltaTime;
        }
        else
        {
            animator.SetBool("Move", false);
        }
    }

    void PlaySound()
    {
        if (audioSource == null || snakeSound == null)
        {
            Debug.LogWarning("Snake audio reference is missing: " + gameObject.name);
            return;
        }

        if (!soundCoolDown && hearPlayer)
        {
            soundCoolDown = true;
            audioSource.PlayOneShot(snakeSound);
            
            StartCoroutine(SoundCoolDown());
            
        }
        else
        {
            return;
        }

    }

    IEnumerator SoundCoolDown()
    {
        yield return new WaitForSeconds(10f);
        soundCoolDown = false ;
    }
    void Update()
    {
        if (MissionDataScript.isPause)
            return;
        if (snakeState != null)
        {
            snakeState.Invoke();
        }

    }

    public void StopMove(bool isAttacking)
    {
        isAttack = isAttacking;
    }
   
}
