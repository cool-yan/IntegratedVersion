using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
public class GrabScript : MonoBehaviour
{
    public InputAction GrabAction;
    [SerializeField] Animator animator;
    public AudioClip weaponSound;
    public AudioSource audioSource;
    public GameObject snake;
    private RaycastHit hit;
    [SerializeField] ParticleSystem leafDropParticle;
    [SerializeField] ParticleSystem leaf;
    [SerializeField] AudioSource leafSound;
    [SerializeField] AudioClip leafSoundEffect;

    private Ray ray;
    [SerializeField] Transform viewPoint;
    [SerializeField] LayerMask hitLayers;

    [SerializeField] float castRadius = 0.25f;
    [SerializeField] float castDistance = 5f;
    void Awake() 
    {
        animator = GetComponent<Animator>();
    }
    void OnEnable()
    {
        GrabAction = InputSystem.actions.FindAction("Attack");
        GrabAction.performed += OnAttack;
        GrabAction.Enable();
    }

    private void OnDisable()
    {
        GrabAction.performed -= OnAttack;
        GrabAction.Disable();
    }
    private void OnAttack(InputAction.CallbackContext context)
    {
        if (MissionDataScript.isPause) return;
        if (animator.GetBool("Grab")) return;   // 冷却中不能再抓

        animator.SetBool("Grab", true);
        audioSource.PlayOneShot(weaponSound);
        StartCoroutine(CoolDown());

        ray = new Ray(viewPoint.position, viewPoint.forward);
        if (Physics.SphereCast(ray, 0.25f, out RaycastHit hit, 5f, hitLayers, QueryTriggerInteraction.Ignore))
        {
            Debug.Log("Hit: " + hit.collider.name);
            Debug.Log("Tag: " + hit.collider.tag);
            SnakeScript snake = hit.collider.GetComponentInParent<SnakeScript>();
            TreeScript tree = hit.collider.GetComponentInParent<TreeScript>();
            if (snake != null)
            {
                Destroy(snake.gameObject);
                GameManagerScript.CollectedASnake();
            }
            else if (tree != null)
            {
                leaf = Instantiate(leafDropParticle, transform.position + new Vector3(1.0f, 5.0f, 1.0f), leafDropParticle.transform.rotation);
                leaf.Play();
                leafSound.PlayOneShot(leafSoundEffect);
                Destroy(leaf.gameObject, 4f);
            }
        }
    }
    IEnumerator CoolDown()
    {
        yield return new WaitForSeconds(2f);
        animator.SetBool("Grab", false);
    }

    void OnDrawGizmosSelected()
    {
        if (viewPoint == null) return;

        Vector3 start = viewPoint.position;
        Vector3 end = start + viewPoint.forward * castDistance;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(start, castRadius);
        Gizmos.DrawWireSphere(end, castRadius);
    }
}
