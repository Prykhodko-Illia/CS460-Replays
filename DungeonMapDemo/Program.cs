using DungeonMapStarter;

var map = new MapGenerator().Generate(Random.Shared.Next());
Console.Write(new MapPrinter().Render(map));
