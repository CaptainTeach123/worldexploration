#nullable enable
namespace LongNight.Rules
{
    /// <summary>How the simulation runs.</summary>
    public static class Simulation
    {
        /// <summary>Ticks per second. Prediction on the client uses the same step.</summary>
        public const int TickRate = 30;
        public const double Step = 1.0 / TickRate;
        /// <summary>A snapshot is sent every so many ticks.</summary>
        public const int SnapshotEvery = 2;
        /// <summary>Other people and creatures are drawn this far in the past.</summary>
        public const int InterpolationDelayMs = 140;
        /// <summary>The same in a world on this PC, where no snapshot is ever late: a little more than from one to the next.</summary>
        public const int LocalDelayMs = 80;
        /// <summary>Most commands used in one tick, so that a burst cannot become extra speed.</summary>
        public const int MaxInputsPerTick = 3;
        public const int InputBudgetMax = 12;
        public const double InterestRadius = 160;
        /// <summary>Townsfolk are sent only from this near. The camera sees about 30 m, and there are many of them.</summary>
        public const double TownsfolkRadius = 70;
        /// <summary>Demons and the marks of their blows are sent only from this near. It also hides where a pack waits from altered clients.</summary>
        public const double DemonRadius = 60;
        public const int MaxPlayers = 4;
    }

    /// <summary>Speeds in metres per second.</summary>
    public static class Moving
    {
        public const double Walk = 1.7;
        /// <summary>Normal travel. The length of the road is checked against this.</summary>
        public const double Travel = 3.4;
        public const double Sprint = 5.7;
        public const double Crouch = 1.3;
        public const double Block = 1.5;
        public const double Dodge = 8.2;
        public const double DodgeTime = 0.42;
        /// <summary>No blow lands between these times in a dodge.</summary>
        public const double DodgeSafeFrom = 0.05, DodgeSafeUntil = 0.28;
        public const double Acceleration = 14;
        public const double Gravity = 18;
        public const double Jump = 5.2;
        public const double Radius = 0.34;
        public const double Height = 1.78;
    }

    public static class Stamina
    {
        public const double Max = 100;
        public const double Regen = 24;
        public const double RegenDelay = 0.7;
        /// <summary>Running costs little, so that travel stays an adventure rather than a chore.</summary>
        public const double Sprint = 9;
        public const double Dodge = 22;
        public const double Jump = 10;
        public const double BlockHit = 24;
    }

    public static class Hunger
    {
        public const double Max = 100;
        /// <summary>Running empties it faster.</summary>
        public const double Sprint = 1.6;
        public const double Farmer = 0.75;
        /// <summary>Below this, breath returns slowly and rest does not heal.</summary>
        public const double Weak = 20;
        public const double WeakRegen = 0.55;
        /// <summary>Hunger wears people down to this and never kills. How long everything takes is in <see cref="Pace"/>.</summary>
        public const double StarveFloor = 25;
        public const double CookTime = 4;
    }

    /// <summary>How long oil, wood and salt last belongs to the length of the night, and is in <see cref="Pace"/>.</summary>
    public static class Survival
    {
        public const double LanternOilMax = 100;
        /// <summary>What one flask gives.</summary>
        public const double OilInFlask = 55;
        /// <summary>Pieces of wood that begin a camp, and the most that a fire holds.</summary>
        public const int FireStartWood = 3, FireMostWood = 5;
        public const double WardRadius = 5.5;
        /// <summary>How far a ring of salt, and a fire with this share of its fuel, keep packs off. Two pieces of wood make it the wider one.</summary>
        public const double WardHolds = WardRadius + 0.3;
        public static double FireHolds(double share) => share <= 0 ? 0 : share >= 2.0 / FireMostWood ? 7 : 4;
        /// <summary>Health that a bandage gives, and seconds for which an edge stays silvered.</summary>
        public const double BandageHeals = 45, SilverLasts = 240;
        public const double BleedOut = 60;
        public const double ReviveTime = 3.5;
        /// <summary>Health per second from bandages and food while a beast is near.</summary>
        public const double MendRate = 9;
        /// <summary>Health of somebody who was helped up.</summary>
        public const double RaisedHealth = 35;
    }

    /// <summary>The craft of the Professor. Distances are in metres, and rates in health per second.</summary>
    public static class Healing
    {
        /// <summary>How far either aura reaches.</summary>
        public const double AuraRadius = 5;
        /// <summary>What mending gives, and what it gives while a beast is awake within the last number of metres.</summary>
        public const double AuraRate = 0.8, AuraRateInDanger = 0.25, Danger = 45;
        /// <summary>
        /// What the shadow takes from every beast in it, and from her. It leaves her this much, and then lets go of her.
        /// A beast has 950 to 1850 health for each hunter. With 2.5 from it every use of the shadow lost bots fights that
        /// they would have won. With 6 it was a fair wager to finish something with, and too weak when it was played.
        /// </summary>
        public const double ShadowHarm = 9, ShadowCost = 1.5, ShadowLeaves = 12;
        /// <summary>The same from a demon, of which there are many: with 2.5 a Ribling lived for nine seconds in it. Asked through <see cref="Means"/>.</summary>
        public const double ShadowHarmSmall = 6;
        /// <summary>Seconds that the change of aura takes, and that have to pass before the next one.</summary>
        public const double TurnTime = 1.5, TurnWait = 6;

        public const double ManaMax = 100, SpellCost = 25;
        /// <summary>Health that the spell gives, over so many seconds, and how far it reaches.</summary>
        public const double SpellHeals = 35, SpellTakes = 1.5, SpellReach = 12;
        /// <summary>How long casting takes, when in that time the spell leaves her hands, and seconds from one to the next.</summary>
        public const double CastTime = 0.9, CastLeaves = 0.5, SpellWait = 3;
        /// <summary>Only somebody who has been this far outside the wall is filled again on coming home.</summary>
        public const double ManaRoam = 60;

        /// <summary>Health that one herb gives to everybody near, over so many seconds.</summary>
        public const double HerbHeals = 25, HerbTakes = 8, HerbRadius = 5;
    }

    /// <summary>What a blade does that is made for the point. The strokes are in <see cref="Weapons"/>.</summary>
    public static class Fencing
    {
        /// <summary>Seconds after a parry in which the next light stroke is a riposte, and how much harder than an ordinary thrust it hits.</summary>
        public const double RiposteTime = 0.8, Riposte = 1.6;
        /// <summary>A little more than most have by their calling, and less than a soldier.</summary>
        public const double ParryTime = 0.26;
    }

    /// <summary>The hook of the Veteran. Metres and seconds.</summary>
    public static class Hooking
    {
        /// <summary>The arm is raised for so long before the hook leaves it, and is free again after so long.</summary>
        public const double Leaves = 0.3, Time = 0.5;
        public const double Speed = 28, Reach = 12, Breath = 18;
        /// <summary>Room for everybody whom it could reach. A night has 24 at most, and a swarm for developers 200.</summary>
        public const int Quarry = 256;
        /// <summary>What it does by itself, and how it shakes what it takes hold of.</summary>
        public const double Harm = 5, Stagger = 0.3;
        /// <summary>Until it can be shot again, and the same when it met nothing.</summary>
        public const double Wait = 7, WaitMissed = 3.5;
        /// <summary>So near to its line a body is caught, beyond its own radius.</summary>
        public const double Width = 0.3;
        /// <summary>A small one is with him after about so long, this far before him, and off its feet for so long after that.</summary>
        public const double DragTime = 0.45, Before = 1.5, Sprawl = 0.5;
        /// <summary>A leader comes so far, in so long, and never nearer than the last.</summary>
        public const double LeaderComes = 2, LeaderTime = 0.3, LeaderBefore = 1.6;
        /// <summary>How fast a great beast brings him, for how long at most, and how much room is left between the two.</summary>
        public const double HaulSpeed = 15, HaulTime = 1.3, HaulBefore = 1.1;
        /// <summary>It lets go by itself, whatever happens, for instance when nothing more is heard of him.</summary>
        public const double MostTime = 2.5;
    }

    /// <summary>Encounters with the named beasts.</summary>
    public static class Hunting
    {
        /// <summary>Nothing wakes nearer than this to anybody, and nothing much further than the second.</summary>
        public const double Clear = 55, Far = 78;
        /// <summary>Chance of a hunt on a night on the road after a night with one, after a silent one, and after two silent ones.</summary>
        internal static readonly double[] Odds = { 0.12, 0.25, 0.4 };
        /// <summary>The odds of a night without packs, which the measured fights and journeys were made with. Great beasts are rare now, because the packs are not.</summary>
        internal static readonly double[] OldOdds = { 0.6, 0.9, 1 };
        /// <summary>Signs before the beast itself. How long they take is in <see cref="Pace"/>.</summary>
        public const int OmenCount = 4;
        /// <summary>How often a beast that broke off comes back in one night.</summary>
        public const int Returns = 2;
        /// <summary>
        /// A fight that has begun goes on after sunrise. In daylight a beast strikes and bears less, and goes as soon
        /// as nobody stands within the last number of metres.
        /// It bears the sun for no longer than the last number of seconds, however close they stand.
        /// </summary>
        public const double SunBlow = 0.75, SunWound = 1.3, SunLeave = 16, SunBears = 45;
        /// <summary>Share of its health that a beast wins back by the next night, and each time it breaks off. This is the price of running.</summary>
        public const double Mends = 0.4, Breath = 0.12;
        /// <summary>Whoever stood within this many metres for this share of the fight has taken part in it.</summary>
        public const double Near = 45, Share = 0.4;
        /// <summary>Health at which a beast changes its manner, once and again, and how long the change takes.</summary>
        public const double SecondManner = 0.6, LastManner = 0.25, TurnTime = 2.8;
        /// <summary>Further away than this for a few seconds, and it has lost you.</summary>
        public const double LoseAt = 52, LoseAfter = 5;
        /// <summary>Seconds for which somebody who dropped out of a fight is still in it.</summary>
        public const double Ghost = 30;

        public static int MannerAt(double health) => health <= LastManner ? 2 : health <= SecondManner ? 1 : 0;
    }

    /// <summary>The end of a character, and the arrival of the next.</summary>
    public static class Dying
    {
        /// <summary>Seconds of dying when nobody is left who could help. With a companion on their feet it is <see cref="Survival.BleedOut"/>.</summary>
        public const double Alone = 5;
        /// <summary>Whoever falls again before dawn has less time each time, and takes longer to raise.</summary>
        public const double LessTime = 15, LeastTime = 20, LongerRaise = 1.5, LongestRaise = 8;
        /// <summary>A newcomer joins a company on the road this many metres behind the last of them.</summary>
        public const double ArriveFrom = 60, ArriveTo = 120;
        /// <summary>Older graves sink into the ground when there are more than this.</summary>
        public const int MostGraves = 40;
    }
}
