using UnityEngine;

/// <summary>
/// Small fish: 20% chance per day if hunger is below 30, age at least 3 days, 2-day cooldown.
/// Predators: 10% chance per day if hunger is below 25, age at least 6 days, 4-day cooldown.
/// All numbers come from SpeciesConfig. The factory refuses offspring above the species cap.
/// </summary>
public class BreedBehavior : MonoBehaviour, IDailyBehavior
{
    public void OnDayTick(Creature self, SimContext ctx)
    {
        var cfg = self.Config;
        if (self.BreedCooldown > 0) return;
        if (self.AgeDays < cfg.breedMinAgeDays) return;
        if (self.Hunger >= cfg.breedMaxHunger) return;
        if (Random.value >= cfg.breedChance) return;

        Vector3 nearParent = self.transform.position + (Vector3)(Random.insideUnitCircle * 0.4f);
        var baby = ctx.Factory.Spawn(self.Species, 0f, 0, nearParent, true);
        if (baby != null) self.BreedCooldown = cfg.breedCooldownDays;
    }
}
