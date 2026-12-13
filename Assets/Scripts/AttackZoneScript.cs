using UnityEngine;
using System.Collections;
public class AttackZoneScript : MonoBehaviour
{
    private bool canAttack = true;
    [SerializeField] Animator animator;
    [SerializeField] SnakeScript snakeScript;
    [SerializeField] Rigidbody snake;


    private float attackAnimation = 5f;
    private int attackDamage = 20;
    private float attackCooldown = 10f;
    void Attack()
    {
        if (canAttack)
        {
            StartCoroutine(AttackCooldown());
        }
    }

    IEnumerator AttackCooldown()
    {
        if (canAttack)
        {
            //Debug.log("attack player");
            canAttack = false;
            snakeScript.StopMove(true);
            snake.isKinematic = true;
            animator.SetTrigger("Attack");
            GameManagerScript.Instance.AttackPlayer(attackDamage);
            yield return new WaitForSeconds(attackAnimation);
            snakeScript.StopMove(false);
            snake.isKinematic = false;
            yield return new WaitForSeconds(attackCooldown);
            canAttack = true;
        }
        else 
        {
            snakeScript.StopMove(true);
            yield return new WaitForSeconds(5f);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Player")
        {
            Attack();
        }
        else if(other.gameObject.tag == "Tree")
        {
            snakeScript.hitOtherObject = true;
            StartCoroutine(StopFollowPlayer());
        }
    }
    IEnumerator StopFollowPlayer() 
    {
        yield return new WaitForSeconds(3f);
        snakeScript.hitOtherObject = false;
    }
}
