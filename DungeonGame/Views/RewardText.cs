using DungeonGame.Game;

namespace DungeonGame.Views;

/// <summary>The English words for a <see cref="Reward"/>, as the quest screen and panel show it.</summary>
public static class RewardText
{
    public static string Format(Reward reward) => reward switch
    {
        ItemReward r => Items.NameOf(r.Kind),
        MaxHealthReward r => $"+{r.Amount} maximum health",
        ActionPointsReward r => $"+{r.Amount} AP in the next turn",
        _ => reward.ToString(),
    };
}
