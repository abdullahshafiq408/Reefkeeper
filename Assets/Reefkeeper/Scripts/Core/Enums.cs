// Shared enums used across Reefkeeper.

public enum Species { Algae, SmallFish, Predator }

public enum DeathCause { Starved, Eaten, Pollution, Natural, Event, Removed }

/// <summary>Game states from the CRC card for GameManager.</summary>
public enum GameState { ChoosingActions, DayRunning, EventActive, Win, Lose }

/// <summary>The five player actions (proposal Table 5).</summary>
public enum ReefAction { PlantAlgae, AddSmallFish, RemovePredators, CoolWater, CleanPollution }

/// <summary>Behaviour states of a creature (State pattern, CreatureStateMachine).</summary>
public enum CreatureStateId { Wandering, Foraging, Fleeing, Hunting, Starving, Dead }

/// <summary>How MovementBehavior moves the creature on screen.</summary>
public enum MoveMode { Wander, Forage, Flee, Chase, Idle }
