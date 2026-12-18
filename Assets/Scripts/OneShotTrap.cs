using UnityEngine;

public class OneShotTrap : CollisionDamageSource
{

    public override float Damage(Health health)
    {
        var dmg = health.MaxHealth;
        health.DealDamageMaxHp(dmg);
        return dmg;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
