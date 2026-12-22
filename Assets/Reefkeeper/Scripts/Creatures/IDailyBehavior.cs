/// <summary>
/// COMPONENT pattern. Every behaviour script on a creature that implements this
/// is run once per day by Creature.ApplyDailyRules().
///   Small fish = Creature + MovementBehavior + CreatureStateMachine + EatBehavior + BreedBehavior
///   Predator   = Creature + MovementBehavior + CreatureStateMachine + HuntBehavior + BreedBehavior
/// </summary>
public interface IDailyBehavior
{
    void OnDayTick(Creature self, SimContext ctx);
}
