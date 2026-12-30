import type { ClassId, ItemId, WeaponId } from '@tln/shared/protocol';

/**
 * The four callings. Each one changes what a traveller can do, not only how well.
 * Numbers live here so that the server, the interface and the tests read the same ones.
 */
export interface ClassDef {
  id: ClassId; name: string; epithet: string;
  /** Told on the title screen and kept in the journal. */
  story: string[];
  perks: string[];
  weapons: WeaponId[]; kit: Partial<Record<ItemId, number>>;
  /** Multiplies melee and missile damage dealt. */
  might: number;
  /** Multiplies damage taken. */
  hide: number;
  /** Multiplies the damage that comes through a raised guard. */
  guard: number;
  /** Seconds after raising a guard in which it turns a blow completely. */
  parry: number;
  /** Multiplies how much of each thing fits in the pack. */
  pack: number;
  /** Share of an item's worth that a shop pays. */
  sell: number;
}

const base = { might: 1, hide: 1, guard: 1, parry: 0.22, pack: 1, sell: 0.4 };
export const CLASSES: Record<ClassId, ClassDef> = {
  soldier: {
    ...base, id: 'soldier', name: 'Soldier', epithet: 'The gate was yours to hold.',
    story: [
      'Eleven winters on the walls of Gravehaven. On the last night of the last one, your brother Tam came back from the road after dark and beat on the gate with both fists. The order was to keep it shut. You kept it shut.',
      'In the morning there was no body, only his fingernails in the oak. You handed in your badge and kept the crossbow. Three nights ago a sentry swore he heard Tam on the road again, asking to be let in, and walking north.',
    ],
    perks: ['Carries a sword and a crossbow from the start', 'Strikes a quarter harder, and tires less in a fight', 'Mail turns some of every blow, and the guard lets less through', 'More time to parry'],
    weapons: ['sword', 'crossbow'], kit: { coin: 60, wood: 1, bandage: 2, bread: 2, oil: 1, bolt: 14 }, might: 1.25, hide: 0.85, guard: 0.65, parry: 0.3,
  },
  merchant: {
    ...base, id: 'merchant', name: 'Merchant', epithet: 'You signed for those wagons.',
    story: [
      'Corvin drove the caravan, but the ink on the contract is yours. You sent four wagons and eleven people up that road nine days late in the season, because the price of a reliquary falls after the feast of Saint Veyr.',
      'You have since paid nine of the families. Two would not open the door. What is left of your house fits in one pack, and you have never in your life sold a thing for what it was worth. You mean to walk the route yourself and see what it cost.',
    ],
    perks: ['Paid half as much again for everything sold', 'Can haggle, once a day with each trader. Push too far and they take offence', 'Is shown goods that others are not, and can sell them far from where they were bought', 'Carries half as much again'],
    weapons: ['knife'], kit: { coin: 120, wood: 1, bandage: 1, bread: 2, oil: 1, spice: 1 }, pack: 1.5, sell: 0.6,
  },
  farmer: {
    ...base, id: 'farmer', name: 'Farmer', epithet: 'The field went first.',
    story: [
      'Your family worked forty acres against the trees at Low Aske. Each spring the wood stood a little closer. Your father said it was the light. Then one morning the far furrow had roots in it as thick as a man, and the plough horse would not go past the hedge.',
      'You buried your father, and after the thaw he was not where you had buried him. You know what grows on that road, what feeds you and what is only pretending to be food. The abbey keeps the old field rolls. Someone there knows what was promised to the wood, and by whom.',
    ],
    perks: ['Sees herbs, roots, berries and mushrooms that no one else can find', 'Gathers one more of everything', 'Goes hungry more slowly', 'Swings a woodsman’s axe'],
    weapons: ['axe'], kit: { coin: 35, wood: 3, bandage: 1, bread: 2, oil: 1, turnip: 2, yarrow: 1 },
  },
  cook: {
    ...base, id: 'cook', name: 'Cook', epithet: 'You fed them their last supper.',
    story: [
      'You kept the kitchen at the Drowned Lantern for sixteen years. The night before the caravan left, you fed all eleven: mutton, barley, the good butter. The youngest, a boy of twelve, asked for the recipe to take to his mother.',
      'Since then every pot you make tastes of iron, and people who ate at your table have been calling your name from the trees. You can put heart into a frightened company with one onion and a fire. You are going to find that boy, and he is going to eat.',
    ],
    perks: ['Cooks meals at any camp fire, two bowls at a time', 'Meals heal, fill the belly and hold off hunger for a long while', 'Anyone in the company can eat them', 'Carries a kitchen knife, and knows how to use it'],
    weapons: ['knife'], kit: { coin: 45, wood: 4, bandage: 1, bread: 1, oil: 1, turnip: 3, pork: 2, mushroom: 1 },
  },
};

/** What people in the world say when they first meet each calling. */
export const GREETINGS: Record<string, Partial<Record<ClassId, string>>> = {
  warden_captain: { soldier: 'You did as you were ordered. I gave the order. If one of us has to carry it, let it be me.', merchant: 'Your name is on the contract. I would have come looking for you, if you had not come here first.', farmer: 'Low Aske? We stopped patrolling that far out. I am sorry. We should have said so.', cook: 'You fed them, the night before. I remember. It was the last time I saw anyone in this city laugh.' },
  innkeep: { cook: 'Your apron is still on the hook. The new one burns the barley. Bring the boy home and I will burn hers.', merchant: 'Corvin’s partner. Your coin is good here. I will not say more than that.', soldier: 'Tam drank at that end. I still pour one, some nights. It is always gone by morning.' },
  apothecary: { farmer: 'You have earth under your nails, so you will know yarrow from hemlock. Bring me what you find. The road grows better than my garden.', cook: 'Garlic, salt, a hot bowl. Half my trade is only your trade with longer words.' },
  smith: { soldier: 'Gave back the badge and kept the bow. Good. Badges never stopped a hound.', merchant: 'I know that look. You are about to tell me my own prices.' },
  prior: { merchant: 'He speaks of you. Not with anger. I thought you would want to know that before you went in.', soldier: 'There is a man who stands at our gate each night and asks to be let in. We have not. Do you know his name?', farmer: 'The field rolls. Yes. Sit first. You will want to be sitting.', cook: 'He has eaten nothing since he came. He asks whether you have brought the barley.' },
};
