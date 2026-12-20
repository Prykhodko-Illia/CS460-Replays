namespace DungeonGame.Messages;

/// <summary>
/// Something to tell the player, as data: what happened, to whom, how much. The Model and the controllers
/// add messages to a <see cref="MessageLog"/>; views read the log and choose the words
/// (<c>Views.MessageText</c>). Values are copied when the message is made, so a message keeps saying what
/// was true at that moment.
/// </summary>
public abstract record Message;

/// <summary>A message from a save of Assignment 1, which stored text, not records.</summary>
public sealed record LegacyText(string Text) : Message;
