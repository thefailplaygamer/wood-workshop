namespace WoodWorkshop.Core.Content
{
    /// <summary>
    /// Catches the mistakes that are easy to make while balancing: a typo in an item id, a recipe
    /// with no output, a machine that points at a recipe nobody wrote.
    /// </summary>
    public static class ContentValidator
    {
        /// <summary>
        /// The dowel sizes, and the families that come in them. A family that is missing one
        /// size is the worst of the lot: the machine would quietly keep making the size its
        /// recipe names, and nobody would see why.
        /// </summary>
        /// <summary>
        /// The signs in the room. A colour that is not six hex digits would be read as black,
        /// and a sign that stands for no time at all is gone before anybody sees it.
        /// </summary>
        static void CheckMarks(ContentLoadResult result, ContentDatabase db)
        {
            var kinds = db.MarkKinds;

            // A workshop without signs still works, so this is a word and not a stop.
            if (kinds.Count == 0) result.Warn(ContentLoader.MarksFile, "keine Art von Zeichen");

            for (int i = 0; i < kinds.Count; i++)
            {
                var def = kinds[i];

                if (def.Minutes < 0.5f || def.Minutes > 120f)
                    result.Error(ContentLoader.MarksFile, def.Id +
                                 ": Minuten muessen zwischen 0,5 und 120 liegen, nicht " + def.Minutes);

                string colour = def.Colour ?? "";

                if (colour.Length != 6)
                {
                    result.Error(ContentLoader.MarksFile, def.Id +
                                 ": Farbe braucht sechs Hexziffern, nicht " + colour);
                    continue;
                }

                for (int c = 0; c < colour.Length; c++)
                {
                    char ch = char.ToLowerInvariant(colour[c]);
                    bool hex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f');

                    if (!hex)
                    {
                        result.Error(ContentLoader.MarksFile, def.Id +
                                     ": Farbe ist keine Hexzahl: " + colour);
                        break;
                    }
                }
            }
        }

        static void CheckSizes(ContentLoadResult result, ContentDatabase db)
        {
            var families = new System.Collections.Generic.HashSet<string>();

            for (int i = 0; i < db.Sizes.Count; i++)
            {
                var size = db.Sizes[i];

                if (size.Diameter < 1) result.Error("sizes.json", size.Id + ": Durchmesser unter 1");
                if (size.Length < 1) result.Error("sizes.json", size.Id + ": Laenge unter 1");
                if (size.Seconds <= 0f) result.Error("sizes.json", size.Id + ": Zeitfaktor muss ueber null liegen");
                if (size.Dust < 0) result.Error("sizes.json", size.Id + ": Saegemehl unter null");
                if (string.IsNullOrEmpty(size.Name)) result.Warn("sizes.json", size.Id + ": kein Name");
            }

            foreach (var pair in db.Items)
            {
                var item = pair.Value;
                bool hasFamily = !string.IsNullOrEmpty(item.Family);
                bool hasSize = !string.IsNullOrEmpty(item.Size);

                if (hasFamily != hasSize)
                {
                    result.Error("items.json", item.Id + ": Familie und Groesse gehoeren zusammen");
                    continue;
                }

                if (!hasFamily) continue;

                if (db.Size(item.Size) == null)
                {
                    result.Error("items.json", item.Id + ": unbekannte Groesse " + item.Size);
                    continue;
                }

                families.Add(item.Family);
            }

            foreach (string family in families)
                for (int i = 0; i < db.Sizes.Count; i++)
                    if (db.Sized(family, db.Sizes[i].Id) == null)
                        result.Error("items.json",
                                     family + ": keine Ware in der Groesse " + db.Sizes[i].Id);
        }

        public static void Validate(ContentLoadResult result)
        {
            var db = result.Database;

            foreach (var pair in db.Woods)
            {
                var w = pair.Value;
                if (w.Hardness <= 0f) result.Error("woods.json", w.Id + ": Haerte muss groesser als null sein");
                if (w.Tier < 1) result.Warn("woods.json", w.Id + ": Tier unter 1");
                if (string.IsNullOrEmpty(w.Name)) result.Warn("woods.json", w.Id + ": kein Name");
            }

            foreach (var pair in db.Sectors)
            {
                var s = pair.Value;

                if (s.Outer <= s.Inner)
                    result.Error("sectors.json", s.Id + ": der aeussere Rand liegt nicht hinter dem inneren");
                if (s.Trees < 1) result.Warn("sectors.json", s.Id + ": kein einziger Baum");
                if (s.Woods == null || s.Woods.Count == 0)
                    result.Error("sectors.json", s.Id + ": keine Holzart");
                else
                    foreach (var wood in s.Woods)
                        if (db.Wood(wood) == null)
                            result.Error("sectors.json", s.Id + ": unbekannte Holzart " + wood);

                if (!string.IsNullOrEmpty(s.Right) && db.Upgrade(s.Right) == null)
                    result.Error("sectors.json", s.Id + ": unbekanntes Recht " + s.Right);
            }

            CheckMarket(result, db.Market);
            CheckSizes(result, db);
            CheckMarks(result, db);

            foreach (var pair in db.Items)
            {
                var it = pair.Value;
                if (it.StackSize < 1) result.Error("items.json", it.Id + ": StackSize unter 1");
                if (string.IsNullOrEmpty(it.Name)) result.Warn("items.json", it.Id + ": kein Name");
            }

            foreach (var pair in db.Recipes)
            {
                var r = pair.Value;
                if (r.Seconds <= 0f) result.Error("recipes.json", r.Id + ": Dauer muss groesser als null sein");
                if (r.Output == null || r.Output.Count == 0) result.Error("recipes.json", r.Id + ": kein Ausgang");
                if (string.IsNullOrEmpty(r.Station)) result.Error("recipes.json", r.Id + ": keine Station");
                CheckAmounts(result, "recipes.json", r.Id + " Eingang", r.Input, db);
                CheckAmounts(result, "recipes.json", r.Id + " Ausgang", r.Output, db);
                CheckValueAdded(result, r, db);
            }

            foreach (var pair in db.Machines)
            {
                var m = pair.Value;
                if (m.PriceCents < 0) result.Error("machines.json", m.Id + ": negativer Preis");
                if (m.FootprintX <= 0f || m.FootprintZ <= 0f) result.Error("machines.json", m.Id + ": Grundflaeche ist null");
                foreach (var recipeId in m.Recipes)
                    if (db.Recipe(recipeId) == null)
                        result.Error("machines.json", m.Id + ": unbekanntes Rezept " + recipeId);
            }

            foreach (var pair in db.Cosmetics)
            {
                var c = pair.Value;
                if (c.Kind != "apron" && c.Kind != "hat")
                    result.Error("cosmetics.json", c.Id + ": Art muss apron oder hat sein, nicht " + c.Kind);
                if (c.Need != "none" && c.Need != "dowels" && c.Need != "reputation" && c.Need != "trees")
                    result.Error("cosmetics.json",
                                 c.Id + ": Bedingung muss none, dowels, reputation oder trees sein, nicht " +
                                 c.Need);
                if (c.Need != "none" && c.Amount <= 0)
                    result.Warn("cosmetics.json", c.Id + ": Bedingung ohne Zahl");

                if (!string.IsNullOrEmpty(c.Effect) && c.Effect != Workwear.Carry &&
                    c.Effect != Workwear.Hand && c.Effect != Workwear.Steady &&
                    c.Effect != Workwear.Fell)
                    result.Error("cosmetics.json", c.Id + ": unbekannte Wirkung " + c.Effect);

                if (!string.IsNullOrEmpty(c.Effect) && c.Value <= 0f)
                    result.Error("cosmetics.json", c.Id + ": Wirkung " + c.Effect + " ohne Zahl");
            }

            foreach (var pair in db.Presets)
            {
                var p = pair.Value;

                if (string.IsNullOrEmpty(p.Line))
                {
                    result.Error("looks.json", p.Id + ": keine Zeile");
                    continue;
                }

                var look = Look.Unpack(p.Line);

                if (!string.IsNullOrEmpty(look.Apron) && db.Cosmetic(look.Apron) == null)
                    result.Error("looks.json", p.Id + ": unbekannte Schuerze " + look.Apron);

                if (!string.IsNullOrEmpty(look.Hat) && db.Cosmetic(look.Hat) == null)
                    result.Error("looks.json", p.Id + ": unbekannter Hut " + look.Hat);
            }

            foreach (var pair in db.Belts)
            {
                var belt = pair.Value;
                if (!belt.Lifts) continue;

                if (belt.Junction != Junction.None)
                    result.Error("belts.json", belt.Id + ": ein Aufzug ist keine Weiche");

                if (belt.NeedsSlope)
                    result.Error("belts.json", belt.Id + ": ein Aufzug traegt aufwaerts");
            }

            for (int i = 0; i < db.Awards.Count; i++)
            {
                var a = db.Awards[i];

                if (!Progress.Scores.Known(a.Need))
                {
                    result.Error("awards.json", a.Id + ": unbekannte Zahl " + a.Need);
                    continue;
                }

                if (a.Amount <= 0)
                    result.Error("awards.json", a.Id + ": " + a.Need + " ohne Ziel");
            }

            foreach (var pair in db.Upgrades)
            {
                var u = pair.Value;
                if (u.PriceCents <= 0) result.Warn("upgrades.json", u.Id + ": Preis ist null");
                if (string.IsNullOrEmpty(u.Effect)) result.Error("upgrades.json", u.Id + ": kein Effekt");
                if (u.Kind != "tool" && u.Kind != "crew" && u.Kind != "right" && u.Kind != "perk" &&
                    u.Kind != "forest")
                    result.Error("upgrades.json",
                                 u.Id + ": Art muss tool, crew, right, perk oder forest sein, nicht " +
                                 u.Kind);
                // Only a multiplier has to be above one. An upgrade that unlocks something
                // carries no number at all, and a few of them make a number smaller on
                // purpose: half the mistakes is half of one, not one and a half.
                if (Multiplies(u.Effect) && u.Value <= 1f)
                    result.Warn("upgrades.json", u.Id + ": Wert von " + u.Value + " macht das Spiel nicht besser");

                if (Shrinks(u.Effect) && (u.Value <= 0f || u.Value >= 1f))
                    result.Warn("upgrades.json",
                                u.Id + ": Wert von " + u.Value + " macht das Spiel nicht schneller");
                foreach (var need in u.Requires)
                    if (db.Upgrade(need) == null)
                        result.Error("upgrades.json", u.Id + ": unbekannte Voraussetzung " + need);
            }
        }

        /// <summary>
        /// A step that is worth less at the end than at the start turns the whole game upside
        /// down: the player sells the raw material and never builds a factory. The wood factor
        /// applies to both sides, so comparing base values is enough. The grade does not: scrap
        /// is worth a third, waxed twice as much, and a step that takes scrap and gives back
        /// something whole is exactly the step that should exist.
        /// </summary>
        /// <summary>
        /// The trade's own numbers. A floor above the frame or a grade that pays less than the
        /// one below it would quietly turn the whole economy upside down.
        /// </summary>
        static void CheckMarket(ContentLoadResult result, MarketDef m)
        {
            const string file = "market.json";

            if (m.GlutPieces < 1) result.Error(file, "GlutPieces unter eins");
            if (m.Floor <= 0f || m.Floor > 1f) result.Error(file, "Floor liegt nicht zwischen null und eins");
            if (m.Low > m.High) result.Error(file, "Low liegt ueber High");
            if (m.Floor > m.Low) result.Warn(file, "Der Boden liegt ueber dem unteren Rand, er greift nie");
            if (m.RampCut <= 0f || m.RampCut > 1f)
                result.Error(file, "RampCut liegt nicht zwischen null und eins");
            if (m.DeliveryMarkup < 1f)
                result.Error(file, "DeliveryMarkup unter eins, gekauftes Holz waere billiger als geholtes");
            if (m.LogsPerDelivery < 1) result.Error(file, "LogsPerDelivery unter eins");

            if (m.Scrap >= 1f) result.Error(file, "Ausschuss zahlt so viel wie ein ganzer Duebel");
            if (m.Sanded <= 1f) result.Error(file, "Geschliffen zahlt nicht mehr als roh");
            if (m.Fluted <= m.Sanded) result.Error(file, "Geriffelt zahlt nicht mehr als geschliffen");
            if (m.Waxed <= m.Fluted) result.Error(file, "Gewachst zahlt nicht mehr als geriffelt");
        }

        static void CheckValueAdded(ContentLoadResult result, RecipeDef recipe, ContentDatabase db)
        {
            long inValue = SumValue(recipe.Input, db);
            long outValue = SumValue(recipe.Output, db);
            if (inValue <= 0 || outValue > inValue) return;

            result.Warn("recipes.json", recipe.Id + ": Eingang ist " + inValue +
                        " Cent wert, Ausgang nur " + outValue +
                        ". So lohnt sich der Arbeitsschritt nicht.");
        }

        static long SumValue(System.Collections.Generic.List<ItemAmount> amounts, ContentDatabase db)
        {
            if (amounts == null) return 0;
            long sum = 0;
            foreach (var a in amounts)
            {
                if (a == null || string.IsNullOrEmpty(a.Item)) continue;
                var def = db.Item(a.Item);
                if (def == null) continue;

                // Keep and Any carry no grade of their own, and the factor for those is one.
                sum += (long)(def.BaseValueCents * a.Count *
                              Economy.Pricing.QualityFactor(a.Quality, db));
            }
            return sum;
        }

        static void CheckAmounts(ContentLoadResult result, string file, string where,
            System.Collections.Generic.List<ItemAmount> amounts, ContentDatabase db)
        {
            if (amounts == null) return;
            foreach (var a in amounts)
            {
                if (a == null || string.IsNullOrEmpty(a.Item))
                {
                    result.Error(file, where + ": Eintrag ohne Item");
                    continue;
                }
                if (db.Item(a.Item) == null) result.Error(file, where + ": unbekanntes Item " + a.Item);
                if (a.Count <= 0) result.Error(file, where + ": Menge " + a.Count + " bei " + a.Item);
            }
        }

        /// <summary>
        /// Whether this effect is a factor the game multiplies by, where more is better. An
        /// unlock is not: it is there or it is not.
        /// </summary>
        static bool Multiplies(string effect) =>
            effect != "forest" && effect != "landing" && effect != "dust" && effect != "ramp" &&
            effect != "room" && effect != "light" && effect != "deck" && !Shrinks(effect);

        /// <summary>An effect where a smaller number is the better one.</summary>
        static bool Shrinks(string effect) =>
            effect == "setup_time" || effect == "mistake";
    }
}
