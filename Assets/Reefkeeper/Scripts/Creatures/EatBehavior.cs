using UnityEngine;

/// <summary>Small fish: eat 1 algae when hunger is at least 45, which lowers hunger by 45.</summary>
public class EatBehavior : MonoBehaviour, IDailyBehavior
{
    public void OnDayTick(Creature self, SimContext ctx)
    {
        if (self.Hunger >= self.Config.eatThreshold && ctx.Algae.TryEat(1f))
            self.Feed(self.Config.hungerReliefOnEat);
    }
}
