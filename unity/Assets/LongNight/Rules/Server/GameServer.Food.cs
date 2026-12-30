#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Hunger, eating and cooking.
    public sealed partial class GameServer
    {
        /// <summary>Faster than this counts as running.</summary>
        private const double RunningSpeed = 4.5;

        private void StepBelly(ServerPlayer p, double speed)
        {
            // Nobody grows hungry while their place is only being held for them.
            if (!p.IsHere) return;
            if (p.Sated > 0) p.Sated = Math.Max(0, p.Sated - _dayDt * (p.IsResting ? RestHunger : 1));
            else p.Food = Math.Max(0, p.Food - _pace.HungerDrain * _dayDt * (p.IsResting ? RestHunger : 1) * (speed > RunningSpeed ? Hunger.Sprint : 1) * (p.CallingId == CallingId.Farmer ? Hunger.Farmer : 1));
            bool wasHungry = p.Body.Hungry;
            p.Body.Hungry = p.Food < Hunger.Weak;
            if (p.Body.Hungry && !wasHungry) Toast(p, "You are weak with hunger.");
            if (p.Food == 0 && p.Health > Hunger.StarveFloor) p.Health = Math.Max(Hunger.StarveFloor, p.Health - _pace.StarveRate * _dayDt);
            if (p.Cooking != null) StepPot(p, p.Cooking.Value, speed);
        }

        private void Eat(ServerPlayer p, ItemId item)
        {
            Food? food = Items.Get(item).Food;
            if (food == null) return;
            // Only refuse what would be wasted: a turnip mends nothing, so a full belly has no use for one.
            bool full = p.Food > 95 || food.Filling == 0, well = p.Health >= p.FullHealth || food.Heal == 0;
            if (full && well && _pace.SatedFor(food) <= p.Sated) { Toast(p, "You could not eat another bite."); return; }
            SpendOne(p, item);
            Digest(p, food);
            if (food.Heal > 0) HasHelped(p);
            if (food.Days > 0) Toast(p, "Warm all the way through. That will last.");
            ShareTable(p, item, food);
        }

        private void Digest(ServerPlayer p, Food food)
        {
            p.Food = Math.Min(Hunger.Max, p.Food + food.Filling);
            Mend(p, food.Heal);
            p.Sated = Math.Max(p.Sated, _pace.SatedFor(food));
            if (food.Breath) p.Body.Stamina = p.Calling.Breath;
            if (food.Days > 0) _charms.Bless(p);
        }

        /// <summary>What is boiled in the black kettle turns out to be enough for all.</summary>
        private void ShareTable(ServerPlayer p, ItemId item, Food food)
        {
            double reach = _charms.TableOf(p);
            if (reach == 0) return;
            foreach (ServerPlayer q in _players)
            {
                if (q == p || !q.IsUp || p.DistanceTo(q.Body.X, q.Body.Z) > reach) continue;
                Digest(q, food);
                Toast(q, $"{p.Name} shares {Items.Get(item).Name.ToLowerInvariant()} with you.");
            }
        }

        /// <summary>
        /// Heals with food or linen. In a fight a wound closes slowly, and only if they are left alone long enough: the
        /// next blow that lands undoes what is still to come.
        /// </summary>
        private void Mend(ServerPlayer p, double health) { if (IsInAFight(p)) p.Mending = Math.Min(p.FullHealth, p.Mending + health); else Heal(p, health); }

        private void StepMending(ServerPlayer p)
        {
            if (p.Mending <= 0) return;
            double now = Math.Min(p.Mending, Survival.MendRate * Dt);
            p.Mending = p.Health >= p.FullHealth ? 0 : p.Mending - now;
            Heal(p, now);
        }

        private bool IsInAFight(ServerPlayer p) => Director.Awake is Beast b && b.HasMet && p.DistanceTo(b.X, b.Z) < Hunting.LoseAt || IsPackPressing(p.Body.X, p.Body.Z, PackFight);

        internal void Heal(ServerPlayer p, double health) => p.Health = Math.Max(p.Health, Math.Min(p.FullHealth, p.Health + health));

        private void StartCooking(ServerPlayer p, RecipeId recipe)
        {
            if (p.Cooking != null) return;
            string? why = WhyNotCook(p, recipe);
            if (why != null) { Toast(p, why); return; }
            p.Cooking = recipe; p.CookingTime = 0;
            PlaySound("fire", p.Body.X, p.Body.Y + 0.5, p.Body.Z, 0.5);
        }

        private void StepPot(ServerPlayer p, RecipeId recipe, double speed)
        {
            // Walking off, being hit or losing the fire spoils nothing but the attempt.
            if (speed > 1 || p.Body.Action != ActionId.Move || WhyNotCook(p, recipe) != null) { p.Cooking = null; Toast(p, "You leave the pot."); return; }
            p.CookingTime += Dt;
            if (p.CookingTime < Hunger.CookTime) return;
            Recipe r = Recipes.Get(recipe);
            p.Cooking = null;
            foreach (KeyValuePair<ItemId, int> need in r.Needs) p.Pack.TryTake(need.Key, need.Value);
            Gain(p, r.Makes, r.Bowls);
            Toast(p, $"{Items.Get(r.Makes).Name} ×{r.Bowls}");
        }

        /// <summary>What stops somebody from cooking, or null when nothing does.</summary>
        private string? WhyNotCook(ServerPlayer p, RecipeId recipe)
        {
            if (p.CallingId != CallingId.Cook) return "You would only burn it.";
            if (FireNear(p.Body.X, p.Body.Z, 3.6) == null) return "You need a camp fire to cook on.";
            Recipe r = Recipes.Get(recipe);
            if (!p.Pack.Covers(r.Needs)) return "You do not have what that needs.";
            return Room(p, r.Makes) < r.Bowls ? "You can carry no more of that." : null;
        }
    }
}
