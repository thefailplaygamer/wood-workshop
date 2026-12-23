using System;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tools
{
    /// <summary>
    /// The turning step and what the trade pays for what comes off it. The chain reports count
    /// plain worth, which is the price of the first hundred pieces and of nothing after that.
    /// A works sells thousands an hour, so the glut belongs in any number that claims to say
    /// what an hour brings.
    /// </summary>
    public static class TurningReport
    {
        static readonly string[] Ladder = { "lathe_hand", "lathe_semi", "rod_mill", "cnc_lathe" };

        public static void Print(ContentDatabase db)
        {
            Console.WriteLine("Drehen, Stufe fuer Stufe:");
            Console.WriteLine();
            Console.WriteLine("  Station        Preis        Strom   s je Duebel   Stueck je Stunde  Hand");

            foreach (string id in Ladder)
            {
                var def = db.Machine(id);
                if (def == null || def.Recipes.Count == 0) continue;

                var recipe = db.Recipe(def.Recipes[0]);
                if (recipe == null || recipe.Output.Count == 0) continue;

                double each = recipe.Seconds / recipe.Output[0].Count;
                string hand = def.Level <= AutomationLevel.SemiAuto ? "ja" : "nein";

                Console.WriteLine($"  {def.Id,-14} {def.PriceCents / 100.0,8:0.00} Euro {def.PowerKw,5:0.0} kW" +
                                  $"   {each,10:0.00}   {3600.0 / each,16:0}  {hand}");
            }

            Console.WriteLine();
            Console.WriteLine($"  Der Spieler selbst steht an der Drechselbank, die zweite kostet {db.Upgrade("second_lathe").PriceCents / 100.0:0} Euro.");
            Console.WriteLine("  Alles darueber laeuft ohne ihn, und nur das hebt die Decke des Werks.");
            Console.WriteLine();

            Market(db);
        }

        /// <summary>What a piece fetches once the works sells at the rate it produces.</summary>
        static void Market(ContentDatabase db)
        {
            var rules = db.Market;
            var company = new CompanyState(db, Money.Zero);

            Console.WriteLine("Was der Handel zahlt, nach Menge je Stunde:");
            Console.WriteLine();
            Console.WriteLine("  Stueck je Stunde   Faktor   Fichte roh   Teak gewachst   Rampe davon");

            foreach (int perHour in new[] { 100, 600, 1200, 2400, 6000, 12000 })
            {
                var market = new Market();

                // Two hours to a round, and half of a round is forgotten by the next one, so a
                // steady seller carries about twice an hour's pile.
                market.Took("dowel_8x40", perHour * 4);

                float factor = market.Factor("dowel_8x40", company.Clock, db);
                double plain = Pricing.ValueOf(new ItemKey("dowel_8x40", "spruce"), db).Cents * factor;
                double best = Pricing.ValueOf(new ItemKey("dowel_8x40", "teak", Quality.Waxed), db).Cents * factor;

                Console.WriteLine($"  {perHour,16}   {factor,6:0.000}   {plain,8:0.00} ct   {best,10:0.00} ct" +
                                  $"   {best * rules.RampCut,8:0.00} ct");
            }

            Console.WriteLine();
            Console.WriteLine($"  Der Boden liegt bei {rules.Floor:0.00}, die Halbierung bei {rules.GlutPieces} Stueck.");
            Console.WriteLine("  Solange der Faktor darueber steht, ist mehr Menge noch mehr Geld je Stueck wert.");
        }
    }
}
