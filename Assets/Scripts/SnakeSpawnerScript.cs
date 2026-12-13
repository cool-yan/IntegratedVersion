using UnityEngine;
public class SnakeSpawnerScript : MonoBehaviour
{
    public int spawnAmount;
    public GameObject snakePrefab;
    private Vector3 spawnPosition;
    public SnakeBehavior snakeType;

    private GameObject newSnake;
   
    void Start()
    {
        spawnAmount = MissionDataScript.requiredAmount;
        //Debug.log(spawnAmount);
        for (int i = 0; i < spawnAmount * 4; i++) //400% more snake
        {
            spawnSnake();
        }
    }

    void spawnSnake() 
    {
        snakeType = (SnakeBehavior)Random.Range(0, 2);
                                                         //left boundary                             right boundary
        spawnPosition = new Vector3(Random.Range(transform.position.x - transform.localScale.x / 2, transform.position.x + transform.localScale.x / 2),
                                    Random.Range(transform.position.y - transform.localScale.y / 2, transform.position.y + transform.localScale.y / 2),
                                    Random.Range(transform.position.z - transform.localScale.z / 2, transform.position.z + transform.localScale.z / 2)
                                    );
        newSnake = Instantiate(snakePrefab, spawnPosition, Quaternion.identity); //identity is {0,0,0}
        newSnake.GetComponent<SnakeScript>().snakeType = snakeType;
    }
}
public enum SnakeBehavior 
{
    Aggressive,
    Defensive
}
