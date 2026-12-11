using System;
using AudioSystem;
using UnityEngine;

public class BasicEnemy : MonoBehaviour
{
    [SerializeField] int Health = 5;
    [SerializeField] float attackRadius = 2;
    [SerializeField] LayerMask playerLayer;
    [SerializeField] Animator enemyAnimator;

    [Header("Combat")]
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackCooldown = 1.0f;

    public event Action Attacked;
    public event Action<int> Damaged;
    public event Action Died;

    private float _lastAttackTime = float.NegativeInfinity;
    private bool _isAttacking;

    private void Update()
    {
        checkAttackable();
    }

    void checkAttackable()
    {
        Collider2D col = Physics2D.OverlapCircle(transform.position, attackRadius, playerLayer);

        if (col != null)
        {
            _isAttacking = true;
            enemyAnimator.SetBool("isAttaking", true);
        }
        else
        {
            _isAttacking = false;
            enemyAnimator.SetBool("isAttaking", false);
        }
    }

    /// <summary>
    /// Invocado desde Animation Event en Attack.anim (o manualmente) para aplicar el golpe
    /// y disparar eventos de ataque/daño de forma desacoplada.
    /// </summary>
    public void ExecuteAttackHit()
    {
        if (!_isAttacking) return;
        if (Time.time < _lastAttackTime + attackCooldown) return;

        _lastAttackTime = Time.time;
        Attacked?.Invoke();

        Collider2D col = Physics2D.OverlapCircle(transform.position, attackRadius, playerLayer);
        if (col != null && col.TryGetComponent(out IDamageable damageable))
        {
            damageable.TakeDamage(attackDamage);
        }
    }

    public void getDamage(int damage = 1)
    {
        Health -= damage;
        enemyAnimator.SetTrigger("Hurt");
        Damaged?.Invoke(damage);

        if (Health <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        enemyAnimator.SetTrigger("Hurt");
        Died?.Invoke();
        Destroy(this.gameObject);
    }
}
