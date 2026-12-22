using UnityEngine;

/// <summary>
/// Predators: when hunger is at least 40, one attack per day with a 60% success chance.
/// A catch removes one small fish (cause: Eaten) and lowers hunger by 50.
/// The prey is the fish currently being chased, or else the nearest small fish.
/// </summary>
public class HuntBehavior : MonoBehaviour, IDailyBehavior
{
    public void OnDayTick(Creature self, SimContext ctx)
    {
        if (self.Hunger < self.Config.eatThreshold) return;

        Creature prey = null;
        var machine = self.StateMachine;
        if (machine && machine.Target && machine.Target.IsAlive) prey = machine.Target;

        if (prey == null)
        {
            float best = float.MaxValue;
            var list = ctx.Tracker.Living;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c.Species != Species.SmallFish || !c.IsAlive) continue;
                float d = (c.transform.position - self.transform.position).sqrMagnitude;
                if (d < best) { best = d; prey = c; }
            }
        }
        if (prey == null) return;

        if (Random.value < self.Config.huntSuccessChance)
        {
            prey.Die(DeathCause.Eaten);
            self.Feed(self.Config.hungerReliefOnEat);
        }
    }
}
