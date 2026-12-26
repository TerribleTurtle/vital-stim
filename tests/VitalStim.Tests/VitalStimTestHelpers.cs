using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using VitalStim.Server;

namespace VitalStim.Tests;

internal static class VitalStimTestHelpers
{
    public static string FindRepoRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(System.IO.Path.Combine(current.FullName, "VitalStim.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException($"Could not locate VitalStim.slnx above '{AppContext.BaseDirectory}'.");
    }

    public static (TradersTable Table, Trader Therapist) CreateTherapistTable()
    {
        Trader therapist = new()
        {
            Base = new TraderBase { Id = new MongoId(VitalStimConstants.TherapistTraderId), Name = "Therapist" },
            Dialogue = [],
            QuestAssort = [],
            Assort = new TraderAssort
            {
                Items = [],
                BarterScheme = [],
                LoyalLevelItems = [],
            },
        };

        TradersTable table = new()
        {
            [new MongoId(VitalStimConstants.TherapistTraderId)] = therapist,
        };

        return (table, therapist);
    }
}
