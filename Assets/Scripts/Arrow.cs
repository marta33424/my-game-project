using UnityEngine;

public class Arrow : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitDistance = 0.15f;

    private Health target;
    private int damage;

    public void Initialize(Health target, int damage)
    {
        this.target = target;
        this.damage = damage;

        if (this.target != null)
        {
            RotateTowardsTarget();
        }
    }

    private void Update()
    {
        if (GameManager.IsMatchEnded)
        {
            Destroy(gameObject);
            return;
        }

        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        RotateTowardsTarget();

        Vector3 targetPos = target.transform.position;
        targetPos.z = transform.position.z;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPos,
            speed * Time.deltaTime
        );

        if (Vector2.Distance(transform.position, target.transform.position) <= hitDistance)
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    private void RotateTowardsTarget()
    {
        Vector2 direction = target.transform.position - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}