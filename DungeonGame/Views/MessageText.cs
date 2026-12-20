using DungeonGame.Messages;

namespace DungeonGame.Views;

/// <summary>
/// The English words for every <see cref="Message"/>; both interfaces draw messages through it.
/// A second language would be a second formatter; the Model does not change.
/// </summary>
public static class MessageText
{
    public static string Format(Message message) => message switch
    {
        LegacyText text => text.Text,

        GameStarted { Difficulty: { } difficulty } m => $"New game (seed {m.Seed}, {difficulty}).",
        GameStarted m => $"New game (seed {m.Seed}).",
        GameLoaded m => $"Loaded '{m.Name}'.",
        NoActionPoints => "No action points left.",
        WayBlocked => "The way is blocked.",
        NoTarget { With: PlayerAttack.Sword } => "There is no enemy to attack.",
        NoTarget { With: PlayerAttack.Bolt } => "There is no enemy to cast at.",
        NoTarget => "There is no enemy to use the scroll on.",
        NothingToUse m => $"You have no {m.Item.ToString().ToLowerInvariant()}.",
        EnemyHit m => $"{HitText(m)} {m.Target} for {m.Damage}. {m.Target}: {m.Health}/{m.MaxHealth}." +
                      (m.Defeated ? $" {m.Target} is defeated." : ""),
        MimicRevealed => "The chest is a Mimic!",
        SlimeSplit m => $"{m.Name} splits into {m.Count} small slime{(m.Count == 1 ? "" : "s")}.",
        EnemyActed m => $"{m.Name} {string.Join(", ", m.Steps.Select(Step))}." +
                        (m.PlayerHealth is { } health ? $" Health: {health}/{m.PlayerMaxHealth}." : ""),
        EnemyFrozen m => $"{m.Name} is frozen and skips its turn.",
        PickedUp m => $"You picked up {string.Join(", ", m.Items)}.",
        NothingToPickUp => "There is nothing to pick up.",
        HealthFull => "Your health is already full.",
        PotionDrunk m => $"You drink {m.Potion}: +{m.Healed}. Health: {m.Health}/{m.MaxHealth}.",
        BombExploded { Hits.Count: 0 } => "The bomb explodes. No enemy is hit.",
        BombExploded m => $"The bomb explodes. {string.Join(" ", m.Hits.Select(BombHitText))}",
        Waited => "You wait.",
        CannotDropEquipped m => $"You can't drop the equipped {m.Slot.ToString().ToLowerInvariant()}.",
        Dropped m => $"You drop {m.Item}.",
        AlreadyEquipped m => $"{m.Item} is already equipped.",
        Equipped m => $"You equip {m.Item}.",
        AlreadyActive m => $"{m.Item} is already active.",
        MadeActive m => $"{m.Item} is now active.",
        AchievementUnlocked m => $"★ Achievement unlocked: {m.Name}",
        QuestCompleted m => $"Quest completed: {m.Name}.",
        QuestFailed m => $"Quest failed: {m.Name}.",
        ItemReceived m => $"You receive {m.Item}.",
        MaxHealthRaised m => $"Maximum health +{m.Amount}: {m.MaxHealth}.",
        ActionPointsGranted m => $"+{m.Amount} AP next turn.",
        EnemySpawned m => $"{m.Name} appears at ({m.X}, {m.Y}).",
        SpawnBlocked m => $"Can't spawn at ({m.X}, {m.Y}): the tile is not free.",
        HealthRestored m => $"Health restored: {m.Health}/{m.MaxHealth}.",
        MimicsRevealed { Count: 0 } => "There is no hidden mimic.",
        MimicsRevealed m => $"{m.Count} mimic{(m.Count == 1 ? " is" : "s are")} revealed.",
        Teleported m => $"You teleport to ({m.X}, {m.Y}).",
        TeleportBlocked m => $"Can't teleport to ({m.X}, {m.Y}): not a free floor tile.",
        UnknownDeveloperCommand m => $"Unknown command '{m.Name}'.",
        DeveloperCommandUsage m => $"Usage: {m.Usage}",

        UnknownKey => "Unknown key. Press H for help.",
        UnknownKeyInHelp => "Unknown key. Esc goes back.",
        NothingSelected => "Nothing selected.",
        ItemInspected m => Inspected(m),
        NoGameToSave => "No game to save.",
        GameOverNothingToSave => "The game has ended: there is nothing to save.",
        NoGameToResume => "No game to resume.",
        GameOverStartNew => "The game has ended. Start a new one.",
        InvalidSaveName m => $"A name is letters, digits, spaces, - and _, up to {m.MaxLength}.",
        SaveFailed m => $"Could not save: {m.Reason}",
        GameSaved { Replaced: true } m => $"Game saved as '{m.Name}', replacing the old save.",
        GameSaved m => $"Game saved as '{m.Name}'.",
        NoSuchSave m => $"There is no save named '{m.Name}'.",
        LoadFailed m => $"Can't load '{m.Name}': {m.Reason}",
        ReplayMatched m => $"Replay: {m.Commands} commands played, the same state as recorded.",
        ReplayDiffered m => $"Replay: {m.Commands} commands played, but it differs in {string.Join(", ", m.Fields)}.",
        ReplayBroken m => $"Replay stopped at command {m.Command}: {m.Reason}",
        ReplayUnfinished m => $"Replay: {m.Commands} commands played; it was not finished, so there is no final state to compare.",
        ReplayKeysOnly => "While a replay is watched only <-, ->, G, R and H work.",
        ReplayCannotBeTakenOver m => $"The game at step {m.Step} is over: it cannot be taken over.",
        ReplayStepOutOfRange m => $"There is no step {m.Step}: this replay has steps 0 to {m.LastStep}.",
        NotAStepNumber m => $"'{m.Text}' is not a step number.",

        _ => message.ToString(), // a message without words yet: shown as data rather than lost
    };

    private static string HitText(EnemyHit hit) => hit.With switch
    {
        PlayerAttack.Sword => "You hit",
        PlayerAttack.Bolt => "Your magic bolt hits",
        _ => $"Your {hit.ScrollName} hits",
    };

    private static string Step(EnemyStep step) => step.Kind switch
    {
        EnemyStepKind.Move => "moves",
        EnemyStepKind.Hit => $"hits you for {step.Damage}",
        _ => $"shoots you for {step.Damage}",
    };

    private static string BombHitText(BombHit hit) =>
        $"{hit.Target} takes {hit.Damage}: {hit.Health}/{hit.MaxHealth}." + (hit.Defeated ? $" {hit.Target} is defeated." : "");

    private static string Inspected(ItemInspected m) => m.Effect switch
    {
        ItemEffect.Weapon => $"{m.Item}: {m.Amount} physical damage.",
        ItemEffect.Potion => $"{m.Item}: restores {m.Amount} health, up to the maximum.",
        ItemEffect.FrostScroll => $"{m.Item}: {m.Amount} magical damage to the enemy in front of you; it skips its next turn.",
        ItemEffect.Scroll => $"{m.Item}: {m.Amount} magical damage to the enemy in front of you.",
        ItemEffect.Shield => $"{m.Item}: physical damage you take is reduced by {m.Amount}, to at least {m.Minimum}.",
        ItemEffect.Bomb => $"{m.Item}: {m.Amount} physical damage to every enemy around you.",
        _ => m.Item,
    };
}
