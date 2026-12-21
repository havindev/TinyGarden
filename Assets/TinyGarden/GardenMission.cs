namespace TinyGarden
{
    internal readonly struct GardenMission
    {
        internal enum Goal { Place, Sow, Water, Fertilize, Harvest, Upgrade }

        internal static readonly GardenMission[] Catalog =
        {
            new("Make Room", "Place a pot in AR.", 1, 10, 5),
            new("First Seeds", "Sow seeds in two pots or planting cycles.", 2, 15, 5),
            new("Watering Routine", "Water a plant six times.", 6, 20, 10),
            new("Feed the Garden", "Fertilize two plants.", 2, 20, 10),
            new("First Harvests", "Harvest three flowers.", 3, 45, 15),
            new("Pot Upgrade", "Upgrade any pot type in the Shop.", 1, 25, 10)
        };

        internal readonly string Name;
        internal readonly string Instruction;
        internal readonly int Target;
        internal readonly int Coins;
        internal readonly int Xp;

        GardenMission(string name, string instruction, int target, int coins, int xp)
        {
            Name = name;
            Instruction = instruction;
            Target = target;
            Coins = coins;
            Xp = xp;
        }
    }
}
